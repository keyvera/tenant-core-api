namespace TenantCoreApi.Application.Interfaces;

/// <summary>
/// Interface for managing database transactions.
/// Allows use cases to wrap operations in transactions without depending on Infrastructure.
/// </summary>
public interface ITransactionManager : IAsyncDisposable
{
    /// <summary>
    /// Begins a new database transaction.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Commits the current transaction.
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Rolls back the current transaction.
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
