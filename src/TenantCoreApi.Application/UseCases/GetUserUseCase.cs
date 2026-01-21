using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for getting a user by ID.
/// </summary>
public class GetUserUseCase : IGetUserUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<GetUserUseCase> _logger;

    public GetUserUseCase(
        IUserRepository userRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<GetUserUseCase> logger)
    {
        _userRepository = userRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<UserDto?> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Check tenant-level authorization
        var hasTenantPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "users:read",
            cancellationToken);

        // Check resource-level authorization (if applicable)
        // This allows fine-grained control over which specific users can be read
        var hasResourcePermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "users",
            userId.ToString(),
            "read",
            cancellationToken);

        // User must have either tenant-level or resource-level permission
        if (!hasTenantPermission && !hasResourcePermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to read this user");
        }

        _logger.LogInformation("Getting user {UserId} for tenant {TenantId}", userId, _tenantContext.TenantId);

        var user = await _userRepository.GetByIdAsync(userId, _tenantContext.TenantId, cancellationToken);
        if (user == null)
        {
            return null;
        }

        // SECURITY: Explicit tenant validation (defense in depth)
        // This ensures the retrieved entity belongs to the current tenant
        if (user.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException($"User {userId} does not belong to current tenant");
        }

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}
