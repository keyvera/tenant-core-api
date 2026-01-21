using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for tenant onboarding.
/// </summary>
public interface IOnboardTenantUseCase
{
    Task<OnboardTenantResponse> ExecuteAsync(OnboardTenantRequest request, CancellationToken cancellationToken = default);
}
