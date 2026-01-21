using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for removing a member from a team.
/// </summary>
public class RemoveTeamMemberUseCase : IRemoveTeamMemberUseCase
{
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleAssignmentRepository _roleAssignmentRepository;
    private readonly IKratosService _kratosService;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<RemoveTeamMemberUseCase> _logger;

    public RemoveTeamMemberUseCase(
        ITeamMemberRepository teamMemberRepository,
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IRoleAssignmentRepository roleAssignmentRepository,
        IKratosService kratosService,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<RemoveTeamMemberUseCase> logger)
    {
        _teamMemberRepository = teamMemberRepository;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _roleAssignmentRepository = roleAssignmentRepository;
        _kratosService = kratosService;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid teamId, Guid userId, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "teams",
            teamId.ToString(),
            "members:remove",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to remove team members");
        }

        _logger.LogInformation("Removing user {UserId} from team {TeamId} for tenant {TenantId}", 
            userId, teamId, _tenantContext.TenantId);

        var teamMember = await _teamMemberRepository.GetByUserAndTeamAsync(userId, teamId, _tenantContext.TenantId, cancellationToken);
        if (teamMember == null)
        {
            throw new KeyNotFoundException($"User {userId} is not a member of team {teamId}");
        }

        // SECURITY: Explicit tenant validation (defense in depth)
        // This ensures the retrieved entity belongs to the current tenant
        if (teamMember.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException($"Team member relationship does not belong to current tenant");
        }

        await _teamMemberRepository.DeleteAsync(teamMember, cancellationToken);
        
        // Clean up team-level Keto relation tuples for this user
        // Get all role assignments for the team and delete corresponding Keto tuples
        var teamRoleAssignments = await _roleAssignmentRepository.GetByTeamAsync(teamId, _tenantContext.TenantId, cancellationToken);
        var activeTeamAssignments = teamRoleAssignments.Where(ra => !ra.IsDeleted).ToList();
        
        if (activeTeamAssignments.Any())
        {
            _logger.LogInformation("Cleaning up {Count} team-level Keto relation tuples for user {UserId} from team {TeamId}", 
                activeTeamAssignments.Count, userId, teamId);
            
            foreach (var assignment in activeTeamAssignments)
            {
                // Get the role with permissions
                var role = await _roleRepository.GetByIdAsync(assignment.RoleId, _tenantContext.TenantId, cancellationToken);
                if (role != null && role.RolePermissions != null)
                {
                    // SECURITY: Explicit tenant validation (defense in depth)
                    // This ensures the retrieved entity belongs to the current tenant
                    if (role.TenantId != _tenantContext.TenantId)
                    {
                        _logger.LogWarning("Role {RoleId} does not belong to current tenant. Skipping Keto cleanup for this role.", assignment.RoleId);
                        continue;
                    }
                    foreach (var rolePermission in role.RolePermissions)
                    {
                        // Skip if Permission navigation property is null
                        if (rolePermission.Permission == null)
                        {
                            _logger.LogWarning("RolePermission {RolePermissionId} has null Permission navigation property. Skipping Keto cleanup.", 
                                rolePermission.Id);
                            continue;
                        }

                        try
                        {
                            var subject = $"team:{teamId}";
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
                            // Log but don't fail the removal if Keto cleanup fails
                            _logger.LogWarning(ex, "Failed to delete team-level Keto relation tuple for team {TeamId}, permission {Permission}. Continuing with team member removal.", 
                                teamId, rolePermission.Permission?.Name ?? "unknown");
                        }
                    }
                }
            }
        }
        
        // Update Kratos traits to reflect updated team memberships
        var user = await _userRepository.GetByIdAsync(userId, _tenantContext.TenantId, cancellationToken);
        if (user != null)
        {
            // SECURITY: Explicit tenant validation (defense in depth)
            // This ensures the retrieved entity belongs to the current tenant
            if (user.TenantId != _tenantContext.TenantId)
            {
                throw new UnauthorizedAccessException($"User {userId} does not belong to current tenant");
            }

            // Get updated team memberships after removal
            var teamMemberships = await _teamMemberRepository.GetByUserAsync(userId, _tenantContext.TenantId, cancellationToken);
            var teamIds = teamMemberships.Select(tm => tm.TeamId.ToString()).ToList();

            var traits = new IdentityTraits
            {
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                TenantId = user.TenantId,
                Teams = teamIds // Updated teams list without the removed team
            };

            try
            {
                await _kratosService.UpdateIdentityTraitsAsync(user.KratosIdentityId, traits, cancellationToken);
                _logger.LogInformation("Updated Kratos traits for user {UserId} with updated teams list", userId);
            }
            catch (Exception ex)
            {
                // Log error but don't fail the operation - database is already updated
                // This creates a potential inconsistency, but it's better than failing the removal
                _logger.LogError(ex, "Failed to update Kratos traits for user {UserId} after removing from team {TeamId}. Database and Kratos may be out of sync.", 
                    userId, teamId);
                // Note: In a production system, you might want to implement compensation logic here
                // or use a saga pattern to handle distributed transactions
            }
        }
        
        _logger.LogInformation("Removed user {UserId} from team {TeamId}", userId, teamId);
    }
}
