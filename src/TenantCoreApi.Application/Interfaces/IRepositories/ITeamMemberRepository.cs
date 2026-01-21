using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Application.Interfaces.IRepositories;

/// <summary>
/// Repository interface for TeamMember entity.
/// </summary>
public interface ITeamMemberRepository
{
    Task<TeamMember?> GetByUserAndTeamAsync(Guid userId, Guid teamId, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<TeamMember> CreateAsync(TeamMember teamMember, CancellationToken cancellationToken = default);
    
    Task DeleteAsync(TeamMember teamMember, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<TeamMember>> GetByTeamAsync(Guid teamId, Guid tenantId, CancellationToken cancellationToken = default);
    
    Task<IEnumerable<TeamMember>> GetByUserAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
}
