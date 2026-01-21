using FluentValidation;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Validators;

/// <summary>
/// Validator for ValidateTenantDomainRequest.
/// </summary>
public class ValidateTenantDomainRequestValidator : AbstractValidator<ValidateTenantDomainRequest>
{
    public ValidateTenantDomainRequestValidator()
    {
        RuleFor(x => x.Domain)
            .NotEmpty().WithMessage("Domain is required")
            .MaximumLength(253).WithMessage("Domain must not exceed 253 characters")
            .Matches(@"^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?(\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)*$")
            .WithMessage("Invalid domain format");
    }
}
