using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for deleting (soft delete) a user.
/// </summary>
public class DeleteUserUseCase : IDeleteUserUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleAssignmentRepository _roleAssignmentRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IKratosService _kratosService;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<DeleteUserUseCase> _logger;

    public DeleteUserUseCase(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IRoleAssignmentRepository roleAssignmentRepository,
        ITeamMemberRepository teamMemberRepository,
        IKratosService kratosService,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<DeleteUserUseCase> logger)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _roleAssignmentRepository = roleAssignmentRepository;
        _teamMemberRepository = teamMemberRepository;
        _kratosService = kratosService;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Check tenant-level authorization
        var hasTenantPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "users:delete",
            cancellationToken);

        // Check resource-level authorization (if applicable)
        // This allows fine-grained control over which specific users can be deleted
        var hasResourcePermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "users",
            userId.ToString(),
            "delete",
            cancellationToken);

        // User must have either tenant-level or resource-level permission
        if (!hasTenantPermission && !hasResourcePermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to delete this user");
        }

        _logger.LogInformation("Deleting user {UserId} for tenant {TenantId}", userId, _tenantContext.TenantId);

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

        // Check if user is already deleted
        if (user.IsDeleted)
        {
            throw new InvalidOperationException($"User with ID {userId} is already deleted");
        }

        // Check for active role assignments (optional - could also soft delete them)
        var activeRoleAssignments = await _roleAssignmentRepository.GetByUserAsync(userId, _tenantContext.TenantId, cancellationToken);
        var hasActiveAssignments = activeRoleAssignments.Any(ra => !ra.IsDeleted);
        if (hasActiveAssignments)
        {
            _logger.LogWarning("User {UserId} has active role assignments. They will remain but user will be deactivated.", userId);
        }

        // Check for team memberships (optional - could also remove them)
        var teamMemberships = await _teamMemberRepository.GetByUserAsync(userId, _tenantContext.TenantId, cancellationToken);
        if (teamMemberships.Any())
        {
            _logger.LogWarning("User {UserId} is a member of {Count} teams. Team memberships will remain but user will be deactivated.", userId, teamMemberships.Count());
        }

        // Soft delete - never hard delete
        user.IsDeleted = true;
        user.IsActive = false;
        // UpdatedAt and UpdatedBy will be set automatically by ApplicationDbContext.SaveChangesAsync

        await _userRepository.UpdateAsync(user, cancellationToken);

        // Clean up Keto relation tuples for all user-level permissions
        // Get all role assignments for this user and delete corresponding Keto tuples
        var userRoleAssignments = await _roleAssignmentRepository.GetByUserAsync(userId, _tenantContext.TenantId, cancellationToken);
        var activeAssignments = userRoleAssignments.Where(ra => !ra.IsDeleted).ToList();
        
        if (activeAssignments.Any())
        {
            _logger.LogInformation("Cleaning up {Count} Keto relation tuples for user {UserId}", activeAssignments.Count, userId);
            
            foreach (var assignment in activeAssignments)
            {
                // Get the role with permissions
                var role = await _roleRepository.GetByIdAsync(assignment.RoleId, _tenantContext.TenantId, cancellationToken);
                if (role != null && role.RolePermissions != null)
                {
                    foreach (var rolePermission in role.RolePermissions)
                    {
                        // Skip if Permission navigation property is null
                        if (rolePermission.Permission == null)
                        {
                            _logger.LogWarning("RolePermission {RolePermissionId} has null Permission navigation property for role {RoleId}. Skipping Keto cleanup for this permission.", 
                                rolePermission.Id, role.Id);
                            continue;
                        }

                        try
                        {
                            var subject = $"user:{userId}";
                            var objectId = _tenantContext.TenantId.ToString();
                            var permission = rolePermission.Permission.Name;

                            await _ketoService.DeleteRelationTupleAsync(
                                "tenants",
                                objectId,
                                permission,
                                subject,
                                cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            // Log but don't fail the deletion if Keto cleanup fails
                            _logger.LogWarning(ex, "Failed to delete Keto relation tuple for user {UserId}, permission {Permission}. Continuing with user deletion.", 
                                userId, rolePermission.Permission?.Name ?? "unknown");
                        }
                    }
                }
            }
        }

        // Deactivate Kratos identity
        await _kratosService.DeactivateIdentityAsync(user.KratosIdentityId, cancellationToken);

        _logger.LogInformation("Deleted user {UserId}", userId);
    }
}
