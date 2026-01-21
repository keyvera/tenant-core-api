using FluentValidation;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Validators;

/// <summary>
/// Validator for RemoveAuthenticationMethodRequest.
/// </summary>
public class RemoveAuthenticationMethodRequestValidator : AbstractValidator<RemoveAuthenticationMethodRequest>
{
    public RemoveAuthenticationMethodRequestValidator()
    {
        RuleFor(x => x.Method)
            .NotEmpty()
            .WithMessage("Method is required")
            .Must(method => method == "totp" || method == "webauthn")
            .WithMessage("Method must be either 'totp' or 'webauthn'");
    }
}
