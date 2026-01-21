using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for listing roles.
/// </summary>
public class ListRolesUseCase : IListRolesUseCase
{
    private readonly IRoleRepository _roleRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<ListRolesUseCase> _logger;

    public ListRolesUseCase(
        IRoleRepository roleRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<ListRolesUseCase> logger)
    {
        _roleRepository = roleRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<PagedResponse<RoleDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "roles:read",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to read roles");
        }

        _logger.LogInformation("Listing roles for tenant {TenantId}, page {Page}, pageSize {PageSize}", 
            _tenantContext.TenantId, page, pageSize);

        var skip = (page - 1) * pageSize;
        
        // Get total count and paginated results in parallel for better performance
        var rolesTask = _roleRepository.GetByTenantAsync(_tenantContext.TenantId, skip, pageSize, cancellationToken);
        var totalCountTask = _roleRepository.CountByTenantAsync(_tenantContext.TenantId, cancellationToken);
        
        await Task.WhenAll(rolesTask, totalCountTask);
        
        var roles = await rolesTask;
        var totalCount = await totalCountTask;

        var roleDtos = roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            IsSystemRole = r.IsSystemRole,
            IsActive = r.IsActive,
            Permissions = r.RolePermissions
                .Where(rp => rp.Permission != null) // Filter out null permissions
                .Select(rp => new PermissionDto
                {
                    Id = rp.Permission!.Id,
                    Name = rp.Permission.Name,
                    Description = rp.Permission.Description,
                    Resource = rp.Permission.Resource,
                    Action = rp.Permission.Action
                }).ToList()
        }).ToList();

        return new PagedResponse<RoleDto>
        {
            Items = roleDtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
