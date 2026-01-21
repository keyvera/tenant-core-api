namespace TenantCoreApi.Application.Interfaces;

/// <summary>
/// Tenant context interface for accessing current request's tenant information.
/// </summary>
public interface ITenantContext
{
    Guid TenantId { get; }
    
    string UserId { get; }
    
    string UserEmail { get; }
    
    List<string> Teams { get; }
    
    bool IsAuthenticated { get; }
}
