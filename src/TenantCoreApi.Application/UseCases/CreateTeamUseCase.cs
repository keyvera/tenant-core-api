using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Helpers;
using TenantCoreApi.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for creating a team.
/// </summary>
public class CreateTeamUseCase : ICreateTeamUseCase
{
    private readonly ITeamRepository _teamRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateTeamUseCase> _logger;

    public CreateTeamUseCase(
        ITeamRepository teamRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<CreateTeamUseCase> logger)
    {
        _teamRepository = teamRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<TeamDto> ExecuteAsync(CreateTeamRequest request, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "teams:create",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to create teams");
        }

        _logger.LogInformation("Creating team {TeamName} for tenant {TenantId}", request.Name, _tenantContext.TenantId);

        // Check if team already exists
        var existingTeam = await _teamRepository.GetByNameAsync(request.Name, _tenantContext.TenantId, cancellationToken);
        if (existingTeam != null)
        {
            throw new InvalidOperationException($"Team with name {request.Name} already exists");
        }

        // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
        // Sanitize user-provided inputs to prevent XSS attacks
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            Name = InputSanitizer.Sanitize(request.Name),
            Description = InputSanitizer.SanitizeAllowBasicFormatting(request.Description), // Allow basic formatting for descriptions
            IsActive = true
        };

        await _teamRepository.CreateAsync(team, cancellationToken);
        _logger.LogInformation("Created team {TeamId}", team.Id);

        return new TeamDto
        {
            Id = team.Id,
            Name = team.Name,
            Description = team.Description,
            IsActive = team.IsActive,
            CreatedAt = team.CreatedAt
        };
    }
}
