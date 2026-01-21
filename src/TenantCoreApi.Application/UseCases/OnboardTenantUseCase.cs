using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Helpers;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Domain.Events;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for tenant onboarding.
/// Creates a tenant, admin user, and sets up initial Kratos identity.
/// </summary>
public class OnboardTenantUseCase : IOnboardTenantUseCase
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IUserRepository _userRepository;
    private readonly IKratosService _kratosService;
    private readonly IKetoService _ketoService;
    private readonly ITransactionManager _transactionManager;
    private readonly ILogger<OnboardTenantUseCase> _logger;

    public OnboardTenantUseCase(
        ITenantRepository tenantRepository,
        IUserRepository userRepository,
        IKratosService kratosService,
        IKetoService ketoService,
        ITransactionManager transactionManager,
        ILogger<OnboardTenantUseCase> logger)
    {
        _tenantRepository = tenantRepository;
        _userRepository = userRepository;
        _kratosService = kratosService;
        _ketoService = ketoService;
        _transactionManager = transactionManager;
        _logger = logger;
    }

    public async Task<OnboardTenantResponse> ExecuteAsync(OnboardTenantRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting tenant onboarding for {TenantName}", request.Name);

        // Validate tenant name and domain don't already exist
        var tenantExistsByName = await _tenantRepository.ExistsByNameAsync(request.Name, cancellationToken);
        if (tenantExistsByName)
        {
            throw new InvalidOperationException($"Tenant with name '{request.Name}' already exists");
        }

        if (!string.IsNullOrWhiteSpace(request.Domain))
        {
            var tenantExistsByDomain = await _tenantRepository.ExistsByDomainAsync(request.Domain, cancellationToken);
            if (tenantExistsByDomain)
            {
                throw new InvalidOperationException($"Tenant with domain '{request.Domain}' already exists");
            }
        }

        // Use database transaction for tenant and user creation
        // Note: External services (Kratos, Keto) cannot be part of database transaction
        // We'll implement compensation logic for external service failures
        await _transactionManager.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Create tenant entity
            // Tenant's own ID is its TenantId for self-reference
            // Sanitize user-provided inputs to prevent XSS attacks
            // Note: Domain is not sanitized as it's validated as domain format
            var tenantId = Guid.NewGuid();
            var tenant = new Tenant
            {
                Id = tenantId,
                TenantId = tenantId, // Tenant's own ID is its TenantId
                Name = InputSanitizer.Sanitize(request.Name),
                Description = InputSanitizer.SanitizeAllowBasicFormatting(request.Description), // Allow basic formatting for descriptions
                Domain = request.Domain, // Domain is validated, no sanitization needed
                IsActive = true,
                // CreatedAt and CreatedBy will be set by ApplicationDbContext.SaveChangesAsync
                // Note: "system" is used as CreatedBy because tenant onboarding is a public endpoint
                // (no authentication required) and there is no authenticated user context available.
                // This is documented in the architectural requirements for public endpoints.
                CreatedBy = "system"
            };

            await _tenantRepository.CreateAsync(tenant, cancellationToken);
            _logger.LogInformation("Created tenant {TenantId}", tenant.Id);

            // Create Kratos identity for admin user (external service - outside transaction)
            var createIdentityRequest = new CreateIdentityRequest
            {
                Email = request.AdminEmail,
                Password = request.AdminPassword,
                FirstName = request.AdminFirstName,
                LastName = request.AdminLastName,
                TenantId = tenant.Id,
                Teams = new List<string>()
            };

            string kratosIdentityId;
            try
            {
                kratosIdentityId = await _kratosService.CreateIdentityAsync(createIdentityRequest, cancellationToken);
                _logger.LogInformation("Created Kratos identity {IdentityId} for admin user", kratosIdentityId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Kratos identity. Rolling back tenant creation.");
                await _transactionManager.RollbackTransactionAsync(cancellationToken);
                throw;
            }

            // Create admin user entity (within transaction)
            // Sanitize user-provided inputs to prevent XSS attacks
            // Note: Email is not sanitized as it's validated as email format
            var adminUser = new User
            {
                Id = Guid.NewGuid(),
                TenantId = tenant.Id,
                KratosIdentityId = kratosIdentityId,
                Email = request.AdminEmail, // Email is validated, no sanitization needed
                FirstName = InputSanitizer.Sanitize(request.AdminFirstName),
                LastName = InputSanitizer.Sanitize(request.AdminLastName),
                IsActive = true
                // CreatedAt and CreatedBy will be set by ApplicationDbContext.SaveChangesAsync
            };

            try
            {
                await _userRepository.CreateAsync(adminUser, cancellationToken);
                _logger.LogInformation("Created admin user {UserId}", adminUser.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create admin user. Rolling back transaction and cleaning up Kratos identity.");
                await _transactionManager.RollbackTransactionAsync(cancellationToken);
                
                // Compensation: Try to clean up Kratos identity
                try
                {
                    await _kratosService.DeactivateIdentityAsync(kratosIdentityId, cancellationToken);
                    _logger.LogInformation("Cleaned up Kratos identity {IdentityId} after user creation failure", kratosIdentityId);
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogError(cleanupEx, "Failed to clean up Kratos identity {IdentityId} after user creation failure. Manual cleanup may be required.", kratosIdentityId);
                }
                
                throw;
            }

            // Commit database transaction
            await _transactionManager.CommitTransactionAsync(cancellationToken);
            _logger.LogInformation("Committed database transaction for tenant onboarding");

            // Create default admin permission in Keto (external service - after transaction)
            // This allows the admin to manage the tenant
            // Note: If this fails, tenant and user are already created, but permission can be created later
            try
            {
                await _ketoService.CreateRelationTupleAsync(
                    "tenants",
                    tenant.Id.ToString(),
                    "admin",
                    $"user:{adminUser.Id}",
                    cancellationToken);

                _logger.LogInformation("Created admin permission in Keto for user {UserId}", adminUser.Id);
            }
            catch (Exception ex)
            {
                // Log error but don't fail the onboarding - permission can be created later
                // Tenant and user are already committed, so we continue
                _logger.LogError(ex, "Failed to create admin permission in Keto for user {UserId}. Permission can be created manually later.", adminUser.Id);
            }

            return new OnboardTenantResponse
            {
                TenantId = tenant.Id,
                TenantName = tenant.Name,
                AdminUserId = adminUser.Id,
                AdminEmail = adminUser.Email,
                KratosIdentityId = kratosIdentityId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during tenant onboarding");
            // Transaction will be rolled back automatically if not committed
            throw;
        }
    }
}
