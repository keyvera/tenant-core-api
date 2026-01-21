using Microsoft.AspNetCore.Mvc;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Constants;
using FluentValidation;

namespace TenantCoreApi.Api.Controllers;

/// <summary>
/// Controller for team management operations.
/// </summary>
[ApiController]
[Route("api/v1/teams")]
public class TeamsController : ControllerBase
{
    private readonly ICreateTeamUseCase _createTeamUseCase;
    private readonly IListTeamsUseCase _listTeamsUseCase;
    private readonly IAddTeamMemberUseCase _addTeamMemberUseCase;
    private readonly IRemoveTeamMemberUseCase _removeTeamMemberUseCase;
    private readonly IValidator<CreateTeamRequest> _createValidator;
    private readonly IValidator<AddTeamMemberRequest> _addMemberValidator;
    private readonly ILogger<TeamsController> _logger;

    public TeamsController(
        ICreateTeamUseCase createTeamUseCase,
        IListTeamsUseCase listTeamsUseCase,
        IAddTeamMemberUseCase addTeamMemberUseCase,
        IRemoveTeamMemberUseCase removeTeamMemberUseCase,
        IValidator<CreateTeamRequest> createValidator,
        IValidator<AddTeamMemberRequest> addMemberValidator,
        ILogger<TeamsController> logger)
    {
        _createTeamUseCase = createTeamUseCase;
        _listTeamsUseCase = listTeamsUseCase;
        _addTeamMemberUseCase = addTeamMemberUseCase;
        _removeTeamMemberUseCase = removeTeamMemberUseCase;
        _createValidator = createValidator;
        _addMemberValidator = addMemberValidator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new team.
    /// </summary>
    /// <param name="request">Team creation request containing name and optional description</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created team information</returns>
    /// <response code="201">Team created successfully</response>
    /// <response code="400">Validation error or team name already exists</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpPost]
    [ProducesResponseType(typeof(TeamDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateTeam(
        [FromBody] CreateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            return BadRequest(new ErrorResponse
            {
                Error = ErrorCodes.ValidationError,
                Message = "One or more validation errors occurred",
                ValidationErrors = errors
            });
        }

        var response = await _createTeamUseCase.ExecuteAsync(request, cancellationToken);
        return CreatedAtAction(nameof(CreateTeam), new { id = response.Id }, response);
    }

    /// <summary>
    /// Lists teams with pagination.
    /// </summary>
    /// <param name="page">Page number (1-based, default: 1)</param>
    /// <param name="pageSize">Number of items per page (default: 100, max: 1000)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of teams</returns>
    /// <response code="200">List of teams returned successfully</response>
    /// <response code="400">Invalid pagination parameters</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TeamDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListTeams(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        // Validate pagination parameters
        if (page < 1)
        {
            return BadRequest(new ErrorResponse
            {
                Error = ErrorCodes.ValidationError,
                Message = "Page must be greater than 0"
            });
        }

        if (pageSize < 1 || pageSize > 1000)
        {
            return BadRequest(new ErrorResponse
            {
                Error = ErrorCodes.ValidationError,
                Message = "PageSize must be between 1 and 1000"
            });
        }

        var response = await _listTeamsUseCase.ExecuteAsync(page, pageSize, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Adds a member to a team.
    /// </summary>
    /// <param name="teamId">Team ID (GUID)</param>
    /// <param name="request">Request containing user ID to add to the team</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Team member added successfully</response>
    /// <response code="400">Validation error or user already in team</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    /// <response code="404">Team or user not found</response>
    [HttpPost("{teamId}/members")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddTeamMember(
        Guid teamId,
        [FromBody] AddTeamMemberRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _addMemberValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            return BadRequest(new ErrorResponse
            {
                Error = ErrorCodes.ValidationError,
                Message = "One or more validation errors occurred",
                ValidationErrors = errors
            });
        }

        await _addTeamMemberUseCase.ExecuteAsync(teamId, request.UserId, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Removes a member from a team.
    /// </summary>
    /// <param name="teamId">Team ID (GUID)</param>
    /// <param name="userId">User ID (GUID) to remove from the team</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Team member removed successfully</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    /// <response code="404">Team member not found</response>
    [HttpDelete("{teamId}/members/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveTeamMember(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await _removeTeamMemberUseCase.ExecuteAsync(teamId, userId, cancellationToken);
        return NoContent();
    }
}
