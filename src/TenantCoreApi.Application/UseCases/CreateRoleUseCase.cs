using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Helpers;
using TenantCoreApi.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for creating a role.
/// </summary>
public class CreateRoleUseCase : ICreateRoleUseCase
{
    private readonly IRoleRepository _roleRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateRoleUseCase> _logger;

    public CreateRoleUseCase(
        IRoleRepository roleRepository,
        IPermissionRepository permissionRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<CreateRoleUseCase> logger)
    {
        _roleRepository = roleRepository;
        _permissionRepository = permissionRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<RoleDto> ExecuteAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "roles:create",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to create roles");
        }

        _logger.LogInformation("Creating role {RoleName} for tenant {TenantId}", request.Name, _tenantContext.TenantId);

        // Check if role already exists
        var existingRole = await _roleRepository.GetByNameAsync(request.Name, _tenantContext.TenantId, cancellationToken);
        if (existingRole != null)
        {
            throw new InvalidOperationException($"Role with name {request.Name} already exists");
        }

        // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
        // Sanitize user-provided inputs to prevent XSS attacks
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            Name = InputSanitizer.Sanitize(request.Name),
            Description = InputSanitizer.SanitizeAllowBasicFormatting(request.Description), // Allow basic formatting for descriptions
            IsSystemRole = false,
            IsActive = true
        };

        // Add permissions if provided
        if (request.PermissionIds.Any())
        {
            var permissions = await _permissionRepository.GetByIdsAsync(request.PermissionIds, _tenantContext.TenantId, cancellationToken);
            var permissionList = permissions.ToList();

            if (permissionList.Count != request.PermissionIds.Count)
            {
                // SECURITY: Improve error message to avoid information leakage about other tenants
                // Don't distinguish between "permission doesn't exist" and "permission belongs to another tenant"
                // This prevents attackers from determining if permissions exist in other tenants
                var foundIds = permissionList.Select(p => p.Id).ToHashSet();
                var missingIds = request.PermissionIds.Where(id => !foundIds.Contains(id)).ToList();
                throw new ArgumentException(
                    $"One or more permissions not found or do not belong to current tenant. Invalid permission IDs: {string.Join(", ", missingIds)}");
            }

            foreach (var permission in permissionList)
            {
                // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
                role.RolePermissions.Add(new RolePermission
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantContext.TenantId,
                    RoleId = role.Id,
                    PermissionId = permission.Id
                });
            }
        }

        await _roleRepository.CreateAsync(role, cancellationToken);
        _logger.LogInformation("Created role {RoleId}", role.Id);

        return new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            IsSystemRole = role.IsSystemRole,
            IsActive = role.IsActive,
            Permissions = role.RolePermissions
                .Where(rp => rp.Permission != null) // Filter out null permissions
                .Select(rp => new PermissionDto
                {
                    Id = rp.Permission!.Id,
                    Name = rp.Permission.Name,
                    Description = rp.Permission.Description,
                    Resource = rp.Permission.Resource,
                    Action = rp.Permission.Action
                }).ToList()
        };
    }
}
