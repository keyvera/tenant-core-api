namespace TenantCoreApi.Domain.Events;

/// <summary>
/// Domain event raised when a tenant is successfully onboarded.
/// </summary>
public class TenantOnboardedEvent : DomainEvent
{
    public Guid TenantId { get; init; }
    
    public string TenantName { get; init; } = string.Empty;
    
    public string AdminUserId { get; init; } = string.Empty;
    
    public string AdminEmail { get; init; } = string.Empty;
}
