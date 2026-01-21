using Microsoft.Extensions.Logging;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case for getting authentication methods for the current user.
/// </summary>
public interface IGetAuthenticationMethodsUseCase
{
    Task<AuthenticationMethodsResponse> ExecuteAsync(CancellationToken cancellationToken);
}

public class GetAuthenticationMethodsUseCase : IGetAuthenticationMethodsUseCase
{
    private readonly IKratosService _kratosService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<GetAuthenticationMethodsUseCase> _logger;

    public GetAuthenticationMethodsUseCase(
        IKratosService kratosService,
        ITenantContext tenantContext,
        ILogger<GetAuthenticationMethodsUseCase> logger)
    {
        _kratosService = kratosService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<AuthenticationMethodsResponse> ExecuteAsync(CancellationToken cancellationToken)
    {
        var identityId = _tenantContext.UserId;
        _logger.LogInformation("Getting authentication methods for identity {IdentityId}", identityId);

        var credentials = await _kratosService.GetIdentityCredentialsAsync(identityId, cancellationToken);

        var methods = new List<AuthenticationMethodDto>
        {
            new AuthenticationMethodDto
            {
                Method = "password",
                DisplayName = "Password",
                IsConfigured = credentials.HasPassword,
                Count = credentials.HasPassword ? 1 : 0
            },
            new AuthenticationMethodDto
            {
                Method = "totp",
                DisplayName = "Authenticator App (TOTP)",
                IsConfigured = credentials.HasTotp,
                Count = credentials.TotpCount
            },
            new AuthenticationMethodDto
            {
                Method = "webauthn",
                DisplayName = "Passkey / WebAuthn",
                IsConfigured = credentials.HasWebAuthn,
                Count = credentials.WebAuthnCount
            }
        };

        var mfaEnabled = credentials.HasTotp || credentials.HasWebAuthn;

        _logger.LogInformation("Retrieved authentication methods for identity {IdentityId}: MFA={MfaEnabled}", 
            identityId, mfaEnabled);

        return new AuthenticationMethodsResponse
        {
            Methods = methods,
            MfaEnabled = mfaEnabled
        };
    }
}
