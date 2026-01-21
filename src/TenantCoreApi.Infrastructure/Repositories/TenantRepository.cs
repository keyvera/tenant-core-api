using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Tenant entity.
/// </summary>
public class TenantRepository : ITenantRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public TenantRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<Tenant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // SECURITY: Enforce tenant isolation - users can only query their own tenant
        // This prevents cross-tenant data access attacks
        return await _context.Tenants
            .Where(t => t.Id == id && t.Id == _tenantContext.TenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Tenant> CreateAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync(cancellationToken);
        return tenant;
    }

    public async Task UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        // SECURITY: Validate that tenant can only update their own record
        // This prevents cross-tenant data modification attacks
        if (tenant.Id != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException(
                $"Cannot update tenant {tenant.Id}. Current tenant: {_tenantContext.TenantId}");
        }
        
        // Also validate TenantId matches (defense in depth)
        // For Tenant entity, TenantId should equal the tenant's own Id
        if (tenant.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException(
                $"Cannot update tenant with TenantId {tenant.TenantId}. Current tenant: {_tenantContext.TenantId}");
        }
        
        _context.Tenants.Update(tenant);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // SECURITY: Enforce tenant isolation to prevent tenant enumeration attacks
        // This method is used in OnboardTenantUseCase (public endpoint) where tenant context may not be available.
        // For authenticated endpoints, only allow checking existence of current tenant.
        // For onboarding (no tenant context), allow checking any tenant (needed for uniqueness validation).
        try
        {
            // If tenant context is available, enforce isolation
            if (_tenantContext.TenantId != Guid.Empty)
            {
                return await _context.Tenants
                    .AnyAsync(t => t.Id == id && t.Id == _tenantContext.TenantId, cancellationToken);
            }
        }
        catch (InvalidOperationException)
        {
            // Tenant context not available (e.g., during onboarding) - allow global check
            // This is acceptable for public onboarding endpoint
        }
        
        // Fallback: Allow global check when tenant context is not available (onboarding scenario)
        return await _context.Tenants
            .AnyAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        // SECURITY: This method is used in OnboardTenantUseCase (public endpoint) to check tenant name uniqueness.
        // For authenticated endpoints, tenant name uniqueness should be global (SaaS requirement).
        // The global check is intentional for onboarding to prevent duplicate tenant names across all tenants.
        // Note: This method intentionally does NOT filter by tenant context as tenant names must be globally unique.
        // This is a design decision for multi-tenant SaaS where tenant names serve as unique identifiers.
        return await _context.Tenants
            .AnyAsync(t => !t.IsDeleted && t.Name == name, cancellationToken);
    }

    public async Task<bool> ExistsByDomainAsync(string domain, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            return false;
        }
        
        // SECURITY: This method is used in OnboardTenantUseCase (public endpoint) to check domain uniqueness.
        // For authenticated endpoints, domain uniqueness should be global (SaaS requirement).
        // The global check is intentional for onboarding to prevent duplicate domains across all tenants.
        // Note: This method intentionally does NOT filter by tenant context as domains must be globally unique.
        // This is a design decision for multi-tenant SaaS where domains serve as unique identifiers.
        return await _context.Tenants
            .AnyAsync(t => !t.IsDeleted && t.Domain != null && t.Domain == domain, cancellationToken);
    }

    public async Task<Tenant?> GetByDomainAsync(string domain, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            return null;
        }
        
        // SECURITY: This method is used for public domain validation (no authentication required).
        // It intentionally does NOT filter by tenant context as it's used to validate domains
        // before authentication. This is safe because we only return basic tenant information
        // (id, name, domain, isActive) which is needed for SSO login flow.
        // Note: This is a public endpoint and does not expose sensitive tenant data.
        return await _context.Tenants
            .Where(t => !t.IsDeleted && t.Domain != null && t.Domain.ToLower() == domain.ToLower())
            .FirstOrDefaultAsync(cancellationToken);
    }
}
