using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Helpers;
using TenantCoreApi.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for creating a permission.
/// </summary>
public class CreatePermissionUseCase : ICreatePermissionUseCase
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreatePermissionUseCase> _logger;

    public CreatePermissionUseCase(
        IPermissionRepository permissionRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<CreatePermissionUseCase> logger)
    {
        _permissionRepository = permissionRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<PermissionDto> ExecuteAsync(string name, string resource, string action, string? description, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "permissions:create",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to create permissions");
        }

        _logger.LogInformation("Creating permission {PermissionName} for tenant {TenantId}", name, _tenantContext.TenantId);

        // Check if permission already exists
        var existingPermission = await _permissionRepository.GetByNameAsync(name, _tenantContext.TenantId, cancellationToken);
        if (existingPermission != null)
        {
            throw new InvalidOperationException($"Permission with name {name} already exists");
        }

        // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
        // Sanitize user-provided inputs to prevent XSS attacks
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            Name = InputSanitizer.Sanitize(name),
            Resource = InputSanitizer.Sanitize(resource),
            Action = InputSanitizer.Sanitize(action),
            Description = InputSanitizer.SanitizeAllowBasicFormatting(description), // Allow basic formatting for descriptions
            IsSystemPermission = false
        };

        await _permissionRepository.CreateAsync(permission, cancellationToken);
        _logger.LogInformation("Created permission {PermissionId}", permission.Id);

        return new PermissionDto
        {
            Id = permission.Id,
            Name = permission.Name,
            Description = permission.Description,
            Resource = permission.Resource,
            Action = permission.Action
        };
    }
}
