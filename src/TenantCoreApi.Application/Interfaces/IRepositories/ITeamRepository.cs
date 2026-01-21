using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for Team entity.
/// </summary>
public interface ITeamRepository
{
    Task<Team?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<Team?> GetByNameAsync(string name, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<Team> CreateAsync(Team team, CancellationToken cancellationToken = default);
    
    Task UpdateAsync(Team team, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<Team>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default);
    
    Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
}
