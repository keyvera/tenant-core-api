using FluentValidation;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Validators;

/// <summary>
/// Validator for OnboardTenantRequest.
/// </summary>
public class OnboardTenantRequestValidator : AbstractValidator<OnboardTenantRequest>
{
    public OnboardTenantRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required")
            .MaximumLength(200).WithMessage("Tenant name must not exceed 200 characters");

        RuleFor(x => x.AdminEmail)
            .NotEmpty().WithMessage("Admin email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(320).WithMessage("Email must not exceed 320 characters");

        RuleFor(x => x.AdminPassword)
            .NotEmpty().WithMessage("Admin password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long")
            .MaximumLength(100).WithMessage("Password must not exceed 100 characters");

        RuleFor(x => x.Domain)
            .MaximumLength(253).WithMessage("Domain must not exceed 253 characters")
            .When(x => !string.IsNullOrEmpty(x.Domain));

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.AdminFirstName)
            .MaximumLength(100).WithMessage("Admin first name must not exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.AdminFirstName));

        RuleFor(x => x.AdminLastName)
            .MaximumLength(100).WithMessage("Admin last name must not exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.AdminLastName));
    }
}
