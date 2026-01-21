using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Helpers;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for updating a user.
/// </summary>
public class UpdateUserUseCase : IUpdateUserUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IKratosService _kratosService;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<UpdateUserUseCase> _logger;

    public UpdateUserUseCase(
        IUserRepository userRepository,
        ITeamMemberRepository teamMemberRepository,
        IKratosService kratosService,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<UpdateUserUseCase> logger)
    {
        _userRepository = userRepository;
        _teamMemberRepository = teamMemberRepository;
        _kratosService = kratosService;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<UserDto> ExecuteAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        // Check tenant-level authorization
        var hasTenantPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "users:update",
            cancellationToken);

        // Check resource-level authorization (if applicable)
        // This allows fine-grained control over which specific users can be updated
        var hasResourcePermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "users",
            userId.ToString(),
            "update",
            cancellationToken);

        // User must have either tenant-level or resource-level permission
        if (!hasTenantPermission && !hasResourcePermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to update this user");
        }

        _logger.LogInformation("Updating user {UserId} for tenant {TenantId}", userId, _tenantContext.TenantId);

        var user = await _userRepository.GetByIdAsync(userId, _tenantContext.TenantId, cancellationToken);
        if (user == null)
        {
            throw new KeyNotFoundException($"User with ID {userId} not found");
        }

        // SECURITY: Explicit tenant validation (defense in depth)
        // This ensures the retrieved entity belongs to the current tenant
        if (user.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException($"User {userId} does not belong to current tenant");
        }

        // SECURITY: Prevent TenantId modification
        // Ensure TenantId cannot be changed during update
        var originalTenantId = user.TenantId;

        // Note: Email updates are not allowed - UpdateUserRequest does not include Email field

        // Update user entity
        // Sanitize user-provided inputs to prevent XSS attacks
        if (request.FirstName != null)
            user.FirstName = InputSanitizer.Sanitize(request.FirstName);
        
        if (request.LastName != null)
            user.LastName = InputSanitizer.Sanitize(request.LastName);
        
        if (request.IsActive.HasValue)
            user.IsActive = request.IsActive.Value;

        // SECURITY: Ensure TenantId was not modified
        if (user.TenantId != originalTenantId)
        {
            throw new UnauthorizedAccessException("Cannot modify TenantId");
        }

        // UpdatedAt and UpdatedBy will be set automatically by ApplicationDbContext.SaveChangesAsync
        await _userRepository.UpdateAsync(user, cancellationToken);

        // Update Kratos identity traits to keep in sync with database
        // Always update to ensure teams are current, even if only IsActive changed
        var teamMemberships = await _teamMemberRepository.GetByUserAsync(userId, _tenantContext.TenantId, cancellationToken);
        var teamIds = teamMemberships.Select(tm => tm.TeamId.ToString()).ToList();

        var traits = new IdentityTraits
        {
            Email = user.Email, // Email is not updated, but included for completeness
            FirstName = user.FirstName,
            LastName = user.LastName,
            TenantId = user.TenantId,
            Teams = teamIds // Get actual team memberships from database
        };

        await _kratosService.UpdateIdentityTraitsAsync(user.KratosIdentityId, traits, cancellationToken);

        _logger.LogInformation("Updated user {UserId}", userId);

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
