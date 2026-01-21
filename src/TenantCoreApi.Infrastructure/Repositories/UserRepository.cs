using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for User entity.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public UserRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<User?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted && u.Id == id && u.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<User?> GetByKratosIdentityIdAsync(string kratosIdentityId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted && u.KratosIdentityId == kratosIdentityId && u.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted && u.Email == email && u.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<User> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        // SECURITY: Validate TenantId matches current tenant context (defense in depth)
        // This prevents cross-tenant data modification attacks
        if (user.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException(
                $"Cannot update entity from tenant {user.TenantId}. Current tenant: {_tenantContext.TenantId}");
        }
        
        _context.Users.Update(user);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<User>> GetByTenantAsync(Guid tenantId, int skip = 0, int take = 100, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted && u.TenantId == tenantId)
            .OrderBy(u => u.Email)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted && u.TenantId == tenantId)
            .CountAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid id, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AnyAsync(u => !u.IsDeleted && u.Id == id && u.TenantId == tenantId, cancellationToken);
    }
}
