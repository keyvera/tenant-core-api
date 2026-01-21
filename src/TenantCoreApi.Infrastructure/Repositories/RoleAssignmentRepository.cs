using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for RoleAssignment entity.
/// </summary>
public class RoleAssignmentRepository : IRoleAssignmentRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public RoleAssignmentRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<RoleAssignment?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.RoleAssignments
            .Include(ra => ra.Role)
            .Include(ra => ra.User)
            .Include(ra => ra.Team)
            .Where(ra => !ra.IsDeleted && ra.Id == id && ra.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<RoleAssignment> CreateAsync(RoleAssignment roleAssignment, CancellationToken cancellationToken = default)
    {
        _context.RoleAssignments.Add(roleAssignment);
        await _context.SaveChangesAsync(cancellationToken);
        return roleAssignment;
    }

    public async Task DeleteAsync(RoleAssignment roleAssignment, CancellationToken cancellationToken = default)
    {
        // SECURITY: Validate TenantId matches current tenant context (defense in depth)
        // This prevents cross-tenant data deletion attacks
        if (roleAssignment.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException(
                $"Cannot delete entity from tenant {roleAssignment.TenantId}. Current tenant: {_tenantContext.TenantId}");
        }
        
        roleAssignment.IsDeleted = true;
        // UpdatedAt and UpdatedBy will be set automatically by ApplicationDbContext.SaveChangesAsync
        _context.RoleAssignments.Update(roleAssignment);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<RoleAssignment>> GetByUserAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.RoleAssignments
            .Include(ra => ra.Role)
            .Where(ra => !ra.IsDeleted && ra.UserId == userId && ra.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<RoleAssignment>> GetByTeamAsync(Guid teamId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.RoleAssignments
            .Include(ra => ra.Role)
            .Where(ra => !ra.IsDeleted && ra.TeamId == teamId && ra.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<RoleAssignment>> GetByRoleAsync(Guid roleId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.RoleAssignments
            .Include(ra => ra.User)
            .Include(ra => ra.Team)
            .Where(ra => !ra.IsDeleted && ra.RoleId == roleId && ra.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }
}
