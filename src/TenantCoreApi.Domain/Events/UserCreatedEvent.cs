namespace TenantCoreApi.Domain.Events;

/// <summary>
/// Domain event raised when a user is created.
/// </summary>
public class UserCreatedEvent : DomainEvent
{
    public Guid UserId { get; init; }
    
    public Guid TenantId { get; init; }
    
    public string KratosIdentityId { get; init; } = string.Empty;
    
    public string Email { get; init; } = string.Empty;
}
