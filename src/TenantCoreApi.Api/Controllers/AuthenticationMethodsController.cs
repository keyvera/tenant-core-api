using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Constants;
using FluentValidation;

namespace TenantCoreApi.Api.Controllers;

/// <summary>
/// Controller for managing user authentication methods (TOTP, WebAuthn).
/// </summary>
[ApiController]
[Route("api/v1/authentication-methods")]
public class AuthenticationMethodsController : ControllerBase
{
    private readonly IGetAuthenticationMethodsUseCase _getAuthenticationMethodsUseCase;
    private readonly IRemoveAuthenticationMethodUseCase _removeAuthenticationMethodUseCase;
    private readonly IValidator<RemoveAuthenticationMethodRequest> _removeValidator;
    private readonly ILogger<AuthenticationMethodsController> _logger;

    public AuthenticationMethodsController(
        IGetAuthenticationMethodsUseCase getAuthenticationMethodsUseCase,
        IRemoveAuthenticationMethodUseCase removeAuthenticationMethodUseCase,
        IValidator<RemoveAuthenticationMethodRequest> removeValidator,
        ILogger<AuthenticationMethodsController> logger)
    {
        _getAuthenticationMethodsUseCase = getAuthenticationMethodsUseCase;
        _removeAuthenticationMethodUseCase = removeAuthenticationMethodUseCase;
        _removeValidator = removeValidator;
        _logger = logger;
    }

    /// <summary>
    /// Gets all authentication methods configured for the current user.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of authentication methods and MFA status</returns>
    /// <response code="200">Authentication methods retrieved successfully</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpGet]
    [ProducesResponseType(typeof(AuthenticationMethodsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAuthenticationMethods(CancellationToken cancellationToken)
    {
        var response = await _getAuthenticationMethodsUseCase.ExecuteAsync(cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Removes an authentication method (TOTP or WebAuthn) from the current user.
    /// </summary>
    /// <param name="request">Request containing the method to remove</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Authentication method removed successfully</response>
    /// <response code="400">Validation error or invalid request</response>
    /// <response code="401">Unauthorized - missing or invalid token</response>
    /// <response code="403">Forbidden - user lacks required permissions</response>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveAuthenticationMethod(
        [FromBody] RemoveAuthenticationMethodRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _removeValidator.ValidateAsync(request, cancellationToken);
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

        await _removeAuthenticationMethodUseCase.ExecuteAsync(request, cancellationToken);
        return NoContent();
    }
}
