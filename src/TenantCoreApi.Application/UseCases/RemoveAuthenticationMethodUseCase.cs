using Microsoft.Extensions.Logging;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case for removing an authentication method from the current user.
/// </summary>
public interface IRemoveAuthenticationMethodUseCase
{
    Task ExecuteAsync(RemoveAuthenticationMethodRequest request, CancellationToken cancellationToken);
}

public class RemoveAuthenticationMethodUseCase : IRemoveAuthenticationMethodUseCase
{
    private readonly IKratosService _kratosService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<RemoveAuthenticationMethodUseCase> _logger;

    public RemoveAuthenticationMethodUseCase(
        IKratosService kratosService,
        ITenantContext tenantContext,
        ILogger<RemoveAuthenticationMethodUseCase> logger)
    {
        _kratosService = kratosService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task ExecuteAsync(RemoveAuthenticationMethodRequest request, CancellationToken cancellationToken)
    {
        var identityId = _tenantContext.UserId;
        
        // Only allow removing TOTP and WebAuthn, not password
        if (request.Method == "password")
        {
            throw new InvalidOperationException("Password cannot be removed via this endpoint. Use password change flow instead.");
        }

        if (request.Method != "totp" && request.Method != "webauthn")
        {
            throw new ArgumentException($"Invalid method: {request.Method}. Only 'totp' and 'webauthn' are supported.", nameof(request));
        }

        _logger.LogInformation("Removing {Method} authentication method for identity {IdentityId}", 
            request.Method, identityId);

        await _kratosService.RemoveCredentialAsync(identityId, request.Method, cancellationToken);

        _logger.LogInformation("Successfully removed {Method} authentication method for identity {IdentityId}", 
            request.Method, identityId);
    }
}
