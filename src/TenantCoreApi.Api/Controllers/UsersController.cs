using Microsoft.AspNetCore.Mvc;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Constants;
using FluentValidation;

namespace TenantCoreApi.Api.Controllers;

/// <summary>
/// Controller for user management operations.
/// </summary>
[ApiController]
[Route("api/v1/users")]
public class UsersController : ControllerBase
{
    private readonly ICreateUserUseCase _createUserUseCase;
    private readonly IGetUserUseCase _getUserUseCase;
    private readonly IListUsersUseCase _listUsersUseCase;
    private readonly IUpdateUserUseCase _updateUserUseCase;
    private readonly IDeleteUserUseCase _deleteUserUseCase;
    private readonly IValidator<CreateUserRequest> _createValidator;
    private readonly IValidator<UpdateUserRequest> _updateValidator;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        ICreateUserUseCase createUserUseCase,
        IGetUserUseCase getUserUseCase,
        IListUsersUseCase listUsersUseCase,
        IUpdateUserUseCase updateUserUseCase,
        IDeleteUserUseCase deleteUserUseCase,
        IValidator<CreateUserRequest> createValidator,
        IValidator<UpdateUserRequest> updateValidator,
        ILogger<UsersController> logger)
    {
        _createUserUseCase = createUserUseCase;
        _getUserUseCase = getUserUseCase;
        _listUsersUseCase = listUsersUseCase;
        _updateUserUseCase = updateUserUseCase;
        _deleteUserUseCase = deleteUserUseCase;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new user.
    /// </summary>
    /// <param name="request">User creation request containing email, password, and optional name fields</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created user information</returns>
    /// <response code="201">User created successfully</response>
    /// <response code="400">Validation error or user already exists</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateUser(
        [FromBody] CreateUserRequest request,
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

        var response = await _createUserUseCase.ExecuteAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetUser), new { id = response.Id }, response);
    }

    /// <summary>
    /// Gets a user by ID.
    /// </summary>
    /// <param name="id">User ID (GUID)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>User information</returns>
    /// <response code="200">User found and returned</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    /// <response code="404">User not found</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(Guid id, CancellationToken cancellationToken)
    {
        var user = await _getUserUseCase.ExecuteAsync(id, cancellationToken);
        if (user == null)
        {
            return NotFound();
        }
        return Ok(user);
    }

    /// <summary>
    /// Lists users with pagination.
    /// </summary>
    /// <param name="page">Page number (1-based, default: 1)</param>
    /// <param name="pageSize">Number of items per page (default: 100, max: 1000)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of users</returns>
    /// <response code="200">List of users returned successfully</response>
    /// <response code="400">Invalid pagination parameters</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListUsers(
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

        var response = await _listUsersUseCase.ExecuteAsync(page, pageSize, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Updates a user.
    /// </summary>
    /// <param name="id">User ID (GUID)</param>
    /// <param name="request">User update request containing fields to update</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated user information</returns>
    /// <response code="200">User updated successfully</response>
    /// <response code="400">Validation error</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    /// <response code="404">User not found</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _updateValidator.ValidateAsync(request, cancellationToken);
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

        var response = await _updateUserUseCase.ExecuteAsync(id, request, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Deletes a user (soft delete).
    /// </summary>
    /// <param name="id">User ID (GUID)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">User deleted successfully</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    /// <response code="404">User not found</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken cancellationToken)
    {
        await _deleteUserUseCase.ExecuteAsync(id, cancellationToken);
        return NoContent();
    }
}
