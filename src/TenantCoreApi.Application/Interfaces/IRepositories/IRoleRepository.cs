using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for Role entity.
/// </summary>
public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<Role?> GetByNameAsync(string name, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<Role> CreateAsync(Role role, CancellationToken cancellationToken = default);
    
    Task UpdateAsync(Role role, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<Role>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default);
    
    Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
}
