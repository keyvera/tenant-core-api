using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Team entity.
/// </summary>
public class TeamRepository : ITeamRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public TeamRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<Team?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Where(t => !t.IsDeleted && t.Id == id && t.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Team?> GetByNameAsync(string name, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Where(t => !t.IsDeleted && t.Name == name && t.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Team> CreateAsync(Team team, CancellationToken cancellationToken = default)
    {
        _context.Teams.Add(team);
        await _context.SaveChangesAsync(cancellationToken);
        return team;
    }

    public async Task UpdateAsync(Team team, CancellationToken cancellationToken = default)
    {
        // SECURITY: Validate TenantId matches current tenant context (defense in depth)
        // This prevents cross-tenant data modification attacks
        if (team.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException(
                $"Cannot update entity from tenant {team.TenantId}. Current tenant: {_tenantContext.TenantId}");
        }
        
        _context.Teams.Update(team);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<Team>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Where(t => !t.IsDeleted && t.TenantId == tenantId)
            .OrderBy(t => t.Name)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Where(t => !t.IsDeleted && t.TenantId == tenantId)
            .CountAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .AnyAsync(t => !t.IsDeleted && t.Id == id && t.TenantId == tenantId, cancellationToken);
    }
}
