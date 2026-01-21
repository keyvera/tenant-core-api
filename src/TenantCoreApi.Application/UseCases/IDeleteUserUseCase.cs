namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for deleting (soft delete) a user.
/// </summary>
public interface IDeleteUserUseCase
{
    Task ExecuteAsync(Guid userId, CancellationToken cancellationToken = default);
}
