using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for listing users.
/// </summary>
public interface IListUsersUseCase
{
    Task<PagedResponse<UserDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default);
}
