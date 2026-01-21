using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for assigning a role to a user or team.
/// </summary>
public class AssignRoleUseCase : IAssignRoleUseCase
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IRoleAssignmentRepository _roleAssignmentRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ITransactionManager _transactionManager;
    private readonly ILogger<AssignRoleUseCase> _logger;

    public AssignRoleUseCase(
        IRoleRepository roleRepository,
        IUserRepository userRepository,
        ITeamRepository teamRepository,
        IRoleAssignmentRepository roleAssignmentRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ITransactionManager transactionManager,
        ILogger<AssignRoleUseCase> logger)
    {
        _roleRepository = roleRepository;
        _userRepository = userRepository;
        _teamRepository = teamRepository;
        _roleAssignmentRepository = roleAssignmentRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _transactionManager = transactionManager;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid roleId, Guid? userId, Guid? teamId, CancellationToken cancellationToken = default)
    {
        // Validate arguments first (before authorization check)
        if (userId.HasValue && teamId.HasValue)
        {
            throw new ArgumentException("Cannot assign role to both user and team. Specify either userId or teamId, not both.");
        }

        if (!userId.HasValue && !teamId.HasValue)
        {
            throw new ArgumentException("Must specify either userId or teamId.");
        }

        // Check authorization after input validation
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "roles:assign",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to assign roles");
        }

        _logger.LogInformation("Assigning role {RoleId} to {SubjectType} {SubjectId} for tenant {TenantId}", 
            roleId, userId.HasValue ? "user" : "team", userId ?? teamId, _tenantContext.TenantId);

        // Verify role exists
        var role = await _roleRepository.GetByIdAsync(roleId, _tenantContext.TenantId, cancellationToken);
        if (role == null)
        {
            throw new KeyNotFoundException($"Role with ID {roleId} not found");
        }

        // SECURITY: Explicit tenant validation (defense in depth)
        // This ensures the retrieved entity belongs to the current tenant
        if (role.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException($"Role {roleId} does not belong to current tenant");
        }

        // Verify user or team exists
        if (userId.HasValue)
        {
            var user = await _userRepository.GetByIdAsync(userId.Value, _tenantContext.TenantId, cancellationToken);
            if (user == null)
            {
                throw new KeyNotFoundException($"User with ID {userId.Value} not found");
            }

            // SECURITY: Explicit tenant validation (defense in depth)
            if (user.TenantId != _tenantContext.TenantId)
            {
                throw new UnauthorizedAccessException($"User {userId.Value} does not belong to current tenant");
            }
        }
        else
        {
            var team = await _teamRepository.GetByIdAsync(teamId!.Value, _tenantContext.TenantId, cancellationToken);
            if (team == null)
            {
                throw new KeyNotFoundException($"Team with ID {teamId.Value} not found");
            }

            // SECURITY: Explicit tenant validation (defense in depth)
            if (team.TenantId != _tenantContext.TenantId)
            {
                throw new UnauthorizedAccessException($"Team {teamId.Value} does not belong to current tenant");
            }
        }

        // Check if assignment already exists
        var existingAssignments = userId.HasValue
            ? await _roleAssignmentRepository.GetByUserAsync(userId.Value, _tenantContext.TenantId, cancellationToken)
            : await _roleAssignmentRepository.GetByTeamAsync(teamId!.Value, _tenantContext.TenantId, cancellationToken);

        if (existingAssignments.Any(ra => ra.RoleId == roleId && !ra.IsDeleted))
        {
            throw new InvalidOperationException("Role assignment already exists");
        }

        // Use database transaction for role assignment creation
        // Note: Keto tuple creation is external and cannot be part of transaction
        // We'll implement rollback logic if Keto creation fails
        RoleAssignment? roleAssignment = null;
        await _transactionManager.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
            roleAssignment = new RoleAssignment
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantContext.TenantId,
                RoleId = roleId,
                UserId = userId,
                TeamId = teamId
            };

            await _roleAssignmentRepository.CreateAsync(roleAssignment, cancellationToken);
            
            // Commit transaction before creating Keto tuples
            // If Keto creation fails, we'll rollback the role assignment
            await _transactionManager.CommitTransactionAsync(cancellationToken);
            _logger.LogInformation("Created role assignment {RoleAssignmentId} for {SubjectType} {SubjectId}", 
                roleAssignment.Id, userId.HasValue ? "user" : "team", userId ?? teamId);
        }
        catch (Exception ex)
        {
            await _transactionManager.RollbackTransactionAsync(cancellationToken);
            _logger.LogError(ex, "Failed to create role assignment. Transaction rolled back.");
            throw;
        }

        // Create Keto relation tuples for all permissions in the role (external service - after transaction)
        // Use the role already fetched above (it includes permissions via eager loading)
        var createdTuples = new List<(string @namespace, string objectId, string relation, string subject)>();
        var subject = userId.HasValue 
            ? $"user:{userId.Value}" 
            : $"team:{teamId!.Value}";
        var objectId = _tenantContext.TenantId.ToString();
        
        if (role.RolePermissions != null && role.RolePermissions.Any())
        {
            foreach (var rolePermission in role.RolePermissions)
            {
                // Skip if Permission navigation property is null
                if (rolePermission.Permission == null)
                {
                    _logger.LogWarning("RolePermission {RolePermissionId} has null Permission navigation property for role {RoleId}. Skipping Keto tuple creation.", 
                        rolePermission.Id, roleId);
                    continue;
                }

                try
                {
                    var permission = rolePermission.Permission.Name;

                    await _ketoService.CreateRelationTupleAsync(
                        "tenants",
                        objectId,
                        permission,
                        subject,
                        cancellationToken);
                    
                    createdTuples.Add(("tenants", objectId, permission, subject));
                    _logger.LogDebug("Created Keto relation tuple for permission {Permission}", permission);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create Keto relation tuple for permission {Permission}. Rolling back all created tuples and role assignment.", 
                        rolePermission.Permission.Name);
                    
                    // Rollback: Delete all successfully created tuples
                    foreach (var tuple in createdTuples)
                    {
                        try
                        {
                            await _ketoService.DeleteRelationTupleAsync(
                                tuple.@namespace,
                                tuple.objectId,
                                tuple.relation,
                                tuple.subject,
                                cancellationToken);
                        }
                        catch (Exception rollbackEx)
                        {
                            _logger.LogError(rollbackEx, "Failed to rollback Keto tuple during error recovery. Manual cleanup may be required.");
                        }
                    }
                    
                    // Rollback: Soft-delete the role assignment
                    if (roleAssignment != null)
                    {
                        try
                        {
                            await _roleAssignmentRepository.DeleteAsync(roleAssignment, cancellationToken);
                            _logger.LogInformation("Rolled back role assignment {RoleAssignmentId} after Keto creation failure", roleAssignment.Id);
                        }
                        catch (Exception rollbackEx)
                        {
                            _logger.LogError(rollbackEx, "Failed to rollback role assignment after Keto creation failure. Manual cleanup may be required.");
                        }
                    }
                    
                    throw new InvalidOperationException($"Failed to create all Keto relation tuples for role assignment. Partial state may exist. Error: {ex.Message}", ex);
                }
            }
        }

        _logger.LogInformation("Assigned role {RoleId} to {SubjectType} {SubjectId} with {Count} permissions", 
            roleId, userId.HasValue ? "user" : "team", userId ?? teamId, createdTuples.Count);
    }
}
