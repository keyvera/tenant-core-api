using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for creating a user.
/// </summary>
public interface ICreateUserUseCase
{
    Task<UserDto> ExecuteAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
}
