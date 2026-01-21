using Microsoft.AspNetCore.Mvc;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Application.Constants;
using FluentValidation;

namespace TenantCoreApi.Api.Controllers;

/// <summary>
/// Controller for tenant management operations.
/// </summary>
[ApiController]
[Route("api/v1/tenants")]
public class TenantsController : ControllerBase
{
    private readonly IOnboardTenantUseCase _onboardTenantUseCase;
    private readonly IValidator<OnboardTenantRequest> _validator;
    private readonly IValidateTenantDomainUseCase _validateTenantDomainUseCase;
    private readonly IValidator<ValidateTenantDomainRequest> _validateDomainValidator;
    private readonly ILogger<TenantsController> _logger;

    public TenantsController(
        IOnboardTenantUseCase onboardTenantUseCase,
        IValidator<OnboardTenantRequest> validator,
        IValidateTenantDomainUseCase validateTenantDomainUseCase,
        IValidator<ValidateTenantDomainRequest> validateDomainValidator,
        ILogger<TenantsController> logger)
    {
        _onboardTenantUseCase = onboardTenantUseCase;
        _validator = validator;
        _validateTenantDomainUseCase = validateTenantDomainUseCase;
        _validateDomainValidator = validateDomainValidator;
        _logger = logger;
    }

    /// <summary>
    /// Onboards a new tenant with an admin user.
    /// This is a public endpoint that does not require authentication.
    /// Creates a tenant, admin user, Kratos identity, and initial Keto permissions.
    /// </summary>
    /// <param name="request">Tenant onboarding request containing tenant details and admin user information</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Onboarding response with tenant and admin user IDs</returns>
    /// <response code="201">Tenant onboarded successfully</response>
    /// <response code="400">Validation error or tenant name/domain already exists</response>
    /// <response code="500">Internal server error during onboarding</response>
    [HttpPost("onboard")]
    [ProducesResponseType(typeof(OnboardTenantResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> OnboardTenant(
        [FromBody] OnboardTenantRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Tenant onboarding request received");

        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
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

        // Let exception handling middleware handle exceptions
        var response = await _onboardTenantUseCase.ExecuteAsync(request, cancellationToken);
        return CreatedAtAction(nameof(OnboardTenant), response);
    }

    /// <summary>
    /// Validates a tenant domain.
    /// This is a public endpoint that does not require authentication.
    /// Used by SSO portal to validate tenant domains before login.
    /// </summary>
    /// <param name="request">Domain validation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation response with tenant information if valid</returns>
    /// <response code="200">Domain validation completed (may be valid or invalid)</response>
    /// <response code="400">Validation error in request</response>
    [HttpPost("validate")]
    [ProducesResponseType(typeof(ValidateTenantDomainResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateTenantDomain(
        [FromBody] ValidateTenantDomainRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Tenant domain validation request received for domain: {Domain}", request.Domain);

        var validationResult = await _validateDomainValidator.ValidateAsync(request, cancellationToken);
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

        // Let exception handling middleware handle exceptions
        var response = await _validateTenantDomainUseCase.ExecuteAsync(request, cancellationToken);
        return Ok(response);
    }
}
