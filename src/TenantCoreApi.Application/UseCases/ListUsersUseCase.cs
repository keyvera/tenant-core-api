using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for listing users.
/// </summary>
public class ListUsersUseCase : IListUsersUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<ListUsersUseCase> _logger;

    public ListUsersUseCase(
        IUserRepository userRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<ListUsersUseCase> logger)
    {
        _userRepository = userRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<PagedResponse<UserDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "users:read",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to read users");
        }

        _logger.LogInformation("Listing users for tenant {TenantId}, page {Page}, pageSize {PageSize}", 
            _tenantContext.TenantId, page, pageSize);

        var skip = (page - 1) * pageSize;
        
        // Get total count and paginated results in parallel for better performance
        var usersTask = _userRepository.GetByTenantAsync(_tenantContext.TenantId, skip, pageSize, cancellationToken);
        var totalCountTask = _userRepository.CountByTenantAsync(_tenantContext.TenantId, cancellationToken);
        
        await Task.WhenAll(usersTask, totalCountTask);
        
        var users = await usersTask;
        var totalCount = await totalCountTask;

        var userDtos = users.Select(u => new UserDto
        {
            Id = u.Id,
            Email = u.Email,
            FirstName = u.FirstName,
            LastName = u.LastName,
            IsActive = u.IsActive,
            CreatedAt = u.CreatedAt
        }).ToList();

        return new PagedResponse<UserDto>
        {
            Items = userDtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
