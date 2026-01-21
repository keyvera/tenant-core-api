using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for creating a permission.
/// </summary>
public interface ICreatePermissionUseCase
{
    Task<PermissionDto> ExecuteAsync(string name, string resource, string action, string? description, CancellationToken cancellationToken = default);
}
