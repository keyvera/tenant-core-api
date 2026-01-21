using Microsoft.AspNetCore.Mvc;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Constants;
using FluentValidation;

namespace TenantCoreApi.Api.Controllers;

/// <summary>
/// Controller for role management operations.
/// </summary>
[ApiController]
[Route("api/v1/roles")]
public class RolesController : ControllerBase
{
    private readonly ICreateRoleUseCase _createRoleUseCase;
    private readonly IListRolesUseCase _listRolesUseCase;
    private readonly IAssignRoleUseCase _assignRoleUseCase;
    private readonly IValidator<CreateRoleRequest> _createValidator;
    private readonly IValidator<AssignRoleRequest> _assignValidator;
    private readonly ILogger<RolesController> _logger;

    public RolesController(
        ICreateRoleUseCase createRoleUseCase,
        IListRolesUseCase listRolesUseCase,
        IAssignRoleUseCase assignRoleUseCase,
        IValidator<CreateRoleRequest> createValidator,
        IValidator<AssignRoleRequest> assignValidator,
        ILogger<RolesController> logger)
    {
        _createRoleUseCase = createRoleUseCase;
        _listRolesUseCase = listRolesUseCase;
        _assignRoleUseCase = assignRoleUseCase;
        _createValidator = createValidator;
        _assignValidator = assignValidator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new role.
    /// </summary>
    /// <param name="request">Role creation request containing name, description, and permission IDs</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created role information with associated permissions</returns>
    /// <response code="201">Role created successfully</response>
    /// <response code="400">Validation error, role name already exists, or permission not found</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpPost]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateRole(
        [FromBody] CreateRoleRequest request,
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

        var response = await _createRoleUseCase.ExecuteAsync(request, cancellationToken);
        return CreatedAtAction(nameof(CreateRole), new { id = response.Id }, response);
    }

    /// <summary>
    /// Lists roles with pagination.
    /// </summary>
    /// <param name="page">Page number (1-based, default: 1)</param>
    /// <param name="pageSize">Number of items per page (default: 100, max: 1000)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of roles with their permissions</returns>
    /// <response code="200">List of roles returned successfully</response>
    /// <response code="400">Invalid pagination parameters</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListRoles(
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

        var response = await _listRolesUseCase.ExecuteAsync(page, pageSize, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Assigns a role to a user or team.
    /// Creates role assignment and corresponding Keto relation tuples for all permissions in the role.
    /// </summary>
    /// <param name="request">Role assignment request containing role ID and either user ID or team ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Role assigned successfully</response>
    /// <response code="400">Validation error - must provide either UserId or TeamId, not both</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    /// <response code="404">Role, user, or team not found</response>
    [HttpPost("assign")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignRole(
        [FromBody] AssignRoleRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _assignValidator.ValidateAsync(request, cancellationToken);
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

        await _assignRoleUseCase.ExecuteAsync(request.RoleId, request.UserId, request.TeamId, cancellationToken);
        return NoContent();
    }
}
