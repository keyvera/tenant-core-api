using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for listing teams.
/// </summary>
public class ListTeamsUseCase : IListTeamsUseCase
{
    private readonly ITeamRepository _teamRepository;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<ListTeamsUseCase> _logger;

    public ListTeamsUseCase(
        ITeamRepository teamRepository,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<ListTeamsUseCase> logger)
    {
        _teamRepository = teamRepository;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<PagedResponse<TeamDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "teams:read",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to read teams");
        }

        _logger.LogInformation("Listing teams for tenant {TenantId}, page {Page}, pageSize {PageSize}", 
            _tenantContext.TenantId, page, pageSize);

        var skip = (page - 1) * pageSize;
        
        // Get total count and paginated results in parallel for better performance
        var teamsTask = _teamRepository.GetByTenantAsync(_tenantContext.TenantId, skip, pageSize, cancellationToken);
        var totalCountTask = _teamRepository.CountByTenantAsync(_tenantContext.TenantId, cancellationToken);
        
        await Task.WhenAll(teamsTask, totalCountTask);
        
        var teams = await teamsTask;
        var totalCount = await totalCountTask;

        var teamDtos = teams.Select(t => new TeamDto
        {
            Id = t.Id,
            Name = t.Name,
            Description = t.Description,
            IsActive = t.IsActive,
            CreatedAt = t.CreatedAt
        }).ToList();

        return new PagedResponse<TeamDto>
        {
            Items = teamDtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
