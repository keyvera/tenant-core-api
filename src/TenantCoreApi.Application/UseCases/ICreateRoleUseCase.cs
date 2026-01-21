using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for creating a role.
/// </summary>
public interface ICreateRoleUseCase
{
    Task<RoleDto> ExecuteAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);
}
