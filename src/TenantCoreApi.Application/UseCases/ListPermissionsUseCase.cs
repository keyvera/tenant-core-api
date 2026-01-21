using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for listing permissions.
/// </summary>
public class ListPermissionsUseCase : IListPermissionsUseCase
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<ListPermissionsUseCase> _logger;

    public ListPermissionsUseCase(
        IPermissionRepository permissionRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<ListPermissionsUseCase> logger)
    {
        _permissionRepository = permissionRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<PagedResponse<PermissionDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "permissions:read",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to read permissions");
        }

        _logger.LogInformation("Listing permissions for tenant {TenantId}, page {Page}, pageSize {PageSize}", 
            _tenantContext.TenantId, page, pageSize);

        var skip = (page - 1) * pageSize;
        
        // Get total count and paginated results in parallel for better performance
        var permissionsTask = _permissionRepository.GetByTenantAsync(_tenantContext.TenantId, skip, pageSize, cancellationToken);
        var totalCountTask = _permissionRepository.CountByTenantAsync(_tenantContext.TenantId, cancellationToken);
        
        await Task.WhenAll(permissionsTask, totalCountTask);
        
        var permissions = await permissionsTask;
        var totalCount = await totalCountTask;

        var permissionDtos = permissions.Select(p => new PermissionDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Resource = p.Resource,
            Action = p.Action
        }).ToList();

        return new PagedResponse<PermissionDto>
        {
            Items = permissionDtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
