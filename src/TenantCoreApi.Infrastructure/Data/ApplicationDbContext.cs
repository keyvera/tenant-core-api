using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Application.Interfaces;

namespace TenantCoreApi.Infrastructure.Data;

/// <summary>
/// Application DbContext with tenant isolation support.
/// </summary>
public class ApplicationDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Team> Teams { get; set; } = null!;
    public DbSet<TeamMember> TeamMembers { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<Permission> Permissions { get; set; } = null!;
    public DbSet<RolePermission> RolePermissions { get; set; } = null!;
    public DbSet<RoleAssignment> RoleAssignments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Note: Global query filters for tenant isolation are applied dynamically
        // in repository methods to avoid issues with tenant context in OnModelCreating
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Set audit fields automatically
        var entries = ChangeTracker.Entries<BaseEntity>();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    // Only set CreatedAt if not already set (allows manual setting for special cases)
                    if (entry.Entity.CreatedAt == default)
                    {
                        entry.Entity.CreatedAt = DateTime.UtcNow;
                    }
                    // Only set CreatedBy if not already set and UserId is available
                    if (string.IsNullOrEmpty(entry.Entity.CreatedBy))
                    {
                        try
                        {
                            entry.Entity.CreatedBy = _tenantContext.UserId;
                        }
                        catch (InvalidOperationException)
                        {
                            // If UserId is not available (e.g., system operations), use "system"
                            entry.Entity.CreatedBy = "system";
                        }
                    }
                    // Only set TenantId if not already set
                    if (entry.Entity.TenantId == Guid.Empty)
                    {
                        try
                        {
                            entry.Entity.TenantId = _tenantContext.TenantId;
                        }
                        catch (InvalidOperationException)
                        {
                            // TenantId must be set - this should not happen in normal operations
                            throw new InvalidOperationException("TenantId must be set for all entities. Ensure tenant context is properly configured.");
                        }
                    }
                    else
                    {
                        // SECURITY: Validate that pre-set TenantId matches current tenant context
                        // This prevents cross-tenant data creation attacks
                        try
                        {
                            if (entry.Entity.TenantId != _tenantContext.TenantId)
                            {
                                throw new UnauthorizedAccessException(
                                    $"Cannot create entity for tenant {entry.Entity.TenantId}. Current tenant: {_tenantContext.TenantId}");
                            }
                        }
                        catch (InvalidOperationException)
                        {
                            // If TenantContext is not available, this is a system operation
                            // Allow it but log a warning (system operations should set TenantId explicitly)
                        }
                    }
                    break;

                case EntityState.Modified:
                    // SECURITY: Validate TenantId matches current tenant context before allowing modification
                    // This prevents cross-tenant data modification attacks
                    try
                    {
                        if (entry.Entity.TenantId != _tenantContext.TenantId)
                        {
                            throw new UnauthorizedAccessException(
                                $"Cannot modify entity from tenant {entry.Entity.TenantId}. Current tenant: {_tenantContext.TenantId}");
                        }
                    }
                    catch (InvalidOperationException)
                    {
                        // If TenantContext is not available, this is a system operation
                        // Allow it but log a warning (system operations should be carefully controlled)
                    }
                    
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    try
                    {
                        entry.Entity.UpdatedBy = _tenantContext.UserId;
                    }
                    catch (InvalidOperationException)
                    {
                        // If UserId is not available, use "system"
                        entry.Entity.UpdatedBy = "system";
                    }
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
