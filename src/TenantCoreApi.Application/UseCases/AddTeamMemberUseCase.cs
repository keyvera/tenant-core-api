using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for adding a member to a team.
/// </summary>
public class AddTeamMemberUseCase : IAddTeamMemberUseCase
{
    private readonly ITeamRepository _teamRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITeamMemberRepository _teamMemberRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<AddTeamMemberUseCase> _logger;

    public AddTeamMemberUseCase(
        ITeamRepository teamRepository,
        IUserRepository userRepository,
        ITeamMemberRepository teamMemberRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<AddTeamMemberUseCase> logger)
    {
        _teamRepository = teamRepository;
        _userRepository = userRepository;
        _teamMemberRepository = teamMemberRepository;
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
            "members:add",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to add team members");
        }

        _logger.LogInformation("Adding user {UserId} to team {TeamId} for tenant {TenantId}", 
            userId, teamId, _tenantContext.TenantId);

        // Verify team exists
        var team = await _teamRepository.GetByIdAsync(teamId, _tenantContext.TenantId, cancellationToken);
        if (team == null)
        {
            throw new KeyNotFoundException($"Team with ID {teamId} not found");
        }

        // SECURITY: Explicit tenant validation (defense in depth)
        // This ensures the retrieved entity belongs to the current tenant
        if (team.TenantId != _tenantContext.TenantId)
        {
            throw new UnauthorizedAccessException($"Team {teamId} does not belong to current tenant");
        }

        // Verify user exists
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

        // Check if already a member
        var existingMember = await _teamMemberRepository.GetByUserAndTeamAsync(userId, teamId, _tenantContext.TenantId, cancellationToken);
        if (existingMember != null)
        {
            throw new InvalidOperationException($"User {userId} is already a member of team {teamId}");
        }

        // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            UserId = userId,
            TeamId = teamId
        };

        await _teamMemberRepository.CreateAsync(teamMember, cancellationToken);
        _logger.LogInformation("Added user {UserId} to team {TeamId}", userId, teamId);
    }
}
