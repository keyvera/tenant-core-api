using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Permission entity.
/// </summary>
public class PermissionRepository : IPermissionRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public PermissionRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<Permission?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .Where(p => !p.IsDeleted && p.Id == id && p.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Permission?> GetByNameAsync(string name, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .Where(p => !p.IsDeleted && p.Name == name && p.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Permission> CreateAsync(Permission permission, CancellationToken cancellationToken = default)
    {
        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync(cancellationToken);
        return permission;
    }

    public async Task<IEnumerable<Permission>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .Where(p => !p.IsDeleted && p.TenantId == tenantId)
            .OrderBy(p => p.Name)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .Where(p => !p.IsDeleted && p.TenantId == tenantId)
            .CountAsync(cancellationToken);
    }

    public async Task<IEnumerable<Permission>> GetByIdsAsync(IEnumerable<Guid> ids, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .Where(p => !p.IsDeleted && ids.Contains(p.Id) && p.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .AnyAsync(p => !p.IsDeleted && p.Id == id && p.TenantId == tenantId, cancellationToken);
    }
}
