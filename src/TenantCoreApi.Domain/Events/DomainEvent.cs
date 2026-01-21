namespace TenantCoreApi.Domain.Events;

/// <summary>
/// Base class for all domain events.
/// Domain events represent something that happened in the domain.
/// </summary>
public abstract class DomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
