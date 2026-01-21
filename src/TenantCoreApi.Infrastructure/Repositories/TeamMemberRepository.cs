using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for TeamMember entity.
/// </summary>
public class TeamMemberRepository : ITeamMemberRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public TeamMemberRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<TeamMember?> GetByUserAndTeamAsync(Guid userId, Guid teamId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.TeamMembers
            .Where(tm => !tm.IsDeleted && tm.UserId == userId && tm.TeamId == teamId && tm.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<TeamMember> CreateAsync(TeamMember teamMember, CancellationToken cancellationToken = default)
    {
        _context.TeamMembers.Add(teamMember);
        await _context.SaveChangesAsync(cancellationToken);
        return teamMember;
    }

    public async Task DeleteAsync(TeamMember teamMember, CancellationToken cancellationToken = default)
    {
        // SECURITY: Validate TenantId matches current tenant context (defense in depth)
        // This prevents cross-tenant data deletion attacks
        if (teamMember.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException(
                $"Cannot delete entity from tenant {teamMember.TenantId}. Current tenant: {_tenantContext.TenantId}");
        }
        
        teamMember.IsDeleted = true;
        // UpdatedAt and UpdatedBy will be set automatically by ApplicationDbContext.SaveChangesAsync
        _context.TeamMembers.Update(teamMember);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<TeamMember>> GetByTeamAsync(Guid teamId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.TeamMembers
            .Include(tm => tm.User)
            .Where(tm => !tm.IsDeleted && tm.TeamId == teamId && tm.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TeamMember>> GetByUserAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.TeamMembers
            .Include(tm => tm.Team)
            .Where(tm => !tm.IsDeleted && tm.UserId == userId && tm.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }
}
