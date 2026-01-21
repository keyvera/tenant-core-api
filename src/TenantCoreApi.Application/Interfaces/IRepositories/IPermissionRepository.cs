using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for Permission entity.
/// </summary>
public interface IPermissionRepository
{
    Task<Permission?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<Permission?> GetByNameAsync(string name, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<Permission> CreateAsync(Permission permission, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<Permission>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default);
    
    Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<Permission>> GetByIdsAsync(IEnumerable<Guid> ids, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
}
