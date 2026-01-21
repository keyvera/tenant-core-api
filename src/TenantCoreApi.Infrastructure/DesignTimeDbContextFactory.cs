using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Data;

namespace TenantCoreApi.Infrastructure;

/// <summary>
/// Design-time factory for creating DbContext instances during migrations.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // For design-time, we create a minimal tenant context
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        
        // Use connection string from environment or default
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        
        optionsBuilder.UseNpgsql(connectionString);
        
        // Create a minimal tenant context for design-time
        var tenantContext = new DesignTimeTenantContext();
        
        return new ApplicationDbContext(optionsBuilder.Options, tenantContext);
    }
    
    private class DesignTimeTenantContext : ITenantContext
    {
        public Guid TenantId => Guid.Empty;
        public string UserId => "system";
        public string UserEmail => "system@localhost";
        public List<string> Teams => new();
        public bool IsAuthenticated => false;
    }
}
