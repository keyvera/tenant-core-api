using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for updating a user.
/// </summary>
public interface IUpdateUserUseCase
{
    Task<UserDto> ExecuteAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
}
