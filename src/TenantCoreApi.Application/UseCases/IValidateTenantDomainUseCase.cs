using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for validating a tenant domain.
/// </summary>
public interface IValidateTenantDomainUseCase
{
    /// <summary>
    /// Validates a tenant domain and returns tenant information if valid.
    /// </summary>
    /// <param name="request">The validation request containing the domain</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation response with tenant information if valid</returns>
    Task<ValidateTenantDomainResponse> ExecuteAsync(ValidateTenantDomainRequest request, CancellationToken cancellationToken = default);
}
