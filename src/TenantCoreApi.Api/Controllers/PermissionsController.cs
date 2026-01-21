using Microsoft.AspNetCore.Mvc;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Constants;
using FluentValidation;

namespace TenantCoreApi.Api.Controllers;

/// <summary>
/// Controller for permission management operations.
/// </summary>
[ApiController]
[Route("api/v1/permissions")]
public class PermissionsController : ControllerBase
{
    private readonly ICreatePermissionUseCase _createPermissionUseCase;
    private readonly IListPermissionsUseCase _listPermissionsUseCase;
    private readonly IValidator<CreatePermissionRequest> _createValidator;
    private readonly ILogger<PermissionsController> _logger;

    public PermissionsController(
        ICreatePermissionUseCase createPermissionUseCase,
        IListPermissionsUseCase listPermissionsUseCase,
        IValidator<CreatePermissionRequest> createValidator,
        ILogger<PermissionsController> logger)
    {
        _createPermissionUseCase = createPermissionUseCase;
        _listPermissionsUseCase = listPermissionsUseCase;
        _createValidator = createValidator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new permission.
    /// </summary>
    /// <param name="request">Permission creation request containing name, resource, action, and optional description</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created permission information</returns>
    /// <response code="201">Permission created successfully</response>
    /// <response code="400">Validation error or permission name already exists</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpPost]
    [ProducesResponseType(typeof(PermissionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreatePermission(
        [FromBody] CreatePermissionRequest request,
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

        var response = await _createPermissionUseCase.ExecuteAsync(
            request.Name, 
            request.Resource, 
            request.Action, 
            request.Description, 
            cancellationToken);
        
        return CreatedAtAction(nameof(CreatePermission), new { id = response.Id }, response);
    }

    /// <summary>
    /// Lists permissions with pagination.
    /// </summary>
    /// <param name="page">Page number (1-based, default: 1)</param>
    /// <param name="pageSize">Number of items per page (default: 100, max: 1000)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of permissions</returns>
    /// <response code="200">List of permissions returned successfully</response>
    /// <response code="400">Invalid pagination parameters</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PermissionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListPermissions(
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

        var response = await _listPermissionsUseCase.ExecuteAsync(page, pageSize, cancellationToken);
        return Ok(response);
    }
}
