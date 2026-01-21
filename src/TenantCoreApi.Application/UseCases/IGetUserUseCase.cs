using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for getting a user by ID.
/// </summary>
public interface IGetUserUseCase
{
    Task<UserDto?> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default);
}
