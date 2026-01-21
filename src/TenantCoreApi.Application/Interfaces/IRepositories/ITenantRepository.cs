using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for Tenant entity.
/// </summary>
public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    Task<Tenant> CreateAsync(Tenant tenant, CancellationToken cancellationToken = default);
    
    Task UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default);
    
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Checks if a tenant with the given name already exists (excluding soft-deleted tenants).
    /// </summary>
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Checks if a tenant with the given domain already exists (excluding soft-deleted tenants).
    /// </summary>
    Task<bool> ExistsByDomainAsync(string domain, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets a tenant by domain. This is a public method used for domain validation.
    /// Note: This method does NOT filter by tenant context as it's used for public domain validation.
    /// </summary>
    Task<Tenant?> GetByDomainAsync(string domain, CancellationToken cancellationToken = default);
}
