using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for RoleAssignment entity.
/// </summary>
public interface IRoleAssignmentRepository
{
    Task<RoleAssignment?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<RoleAssignment> CreateAsync(RoleAssignment roleAssignment, CancellationToken cancellationToken = default);
    
    Task DeleteAsync(RoleAssignment roleAssignment, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<RoleAssignment>> GetByUserAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<RoleAssignment>> GetByTeamAsync(Guid teamId, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<RoleAssignment>> GetByRoleAsync(Guid roleId, Guid tenantId, CancellationToken cancellationToken = default);
}
