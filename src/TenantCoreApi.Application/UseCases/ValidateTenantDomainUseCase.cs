using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces.IRepositories;
using Microsoft.Extensions.Logging;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for validating a tenant domain.
/// This is a public use case that does not require authentication.
/// </summary>
public class ValidateTenantDomainUseCase : IValidateTenantDomainUseCase
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ILogger<ValidateTenantDomainUseCase> _logger;

    public ValidateTenantDomainUseCase(
        ITenantRepository tenantRepository,
        ILogger<ValidateTenantDomainUseCase> logger)
    {
        _tenantRepository = tenantRepository;
        _logger = logger;
    }

    public async Task<ValidateTenantDomainResponse> ExecuteAsync(
        ValidateTenantDomainRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Validating tenant domain: {Domain}", request.Domain);

        // Normalize domain to lowercase for comparison
        var normalizedDomain = request.Domain?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(normalizedDomain))
        {
            _logger.LogWarning("Domain validation failed: domain is empty");
            return new ValidateTenantDomainResponse
            {
                IsValid = false,
                Tenant = null,
                ErrorMessage = "Domain is required"
            };
        }

        // Get tenant by domain
        var tenant = await _tenantRepository.GetByDomainAsync(normalizedDomain, cancellationToken);

        if (tenant == null)
        {
            _logger.LogWarning("Domain validation failed: tenant not found for domain {Domain}", normalizedDomain);
            return new ValidateTenantDomainResponse
            {
                IsValid = false,
                Tenant = null,
                ErrorMessage = "Tenant not found for the provided domain"
            };
        }

        if (!tenant.IsActive)
        {
            _logger.LogWarning("Domain validation failed: tenant {TenantId} is not active", tenant.Id);
            return new ValidateTenantDomainResponse
            {
                IsValid = false,
                Tenant = null,
                ErrorMessage = "Tenant account is not active"
            };
        }

        _logger.LogInformation("Domain validation successful for tenant {TenantId}", tenant.Id);

        // Map tenant entity to DTO
        var tenantDto = new TenantDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Description = tenant.Description,
            Domain = tenant.Domain,
            IsActive = tenant.IsActive,
            CreatedAt = tenant.CreatedAt
        };

        return new ValidateTenantDomainResponse
        {
            IsValid = true,
            Tenant = tenantDto,
            ErrorMessage = null
        };
    }
}
