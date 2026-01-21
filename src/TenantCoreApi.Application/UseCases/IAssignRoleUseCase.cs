namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for assigning a role to a user or team.
/// </summary>
public interface IAssignRoleUseCase
{
    Task ExecuteAsync(Guid roleId, Guid? userId, Guid? teamId, CancellationToken cancellationToken = default);
}
