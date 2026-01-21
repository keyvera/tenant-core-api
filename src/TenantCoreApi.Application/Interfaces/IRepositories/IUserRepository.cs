using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for User entity.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<User?> GetByKratosIdentityIdAsync(string kratosIdentityId, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<User?> GetByEmailAsync(string email, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<User> CreateAsync(User user, CancellationToken cancellationToken = default);
    
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<User>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default);
    
    Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default);
}
