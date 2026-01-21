using FluentValidation;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Validators;

/// <summary>
/// Validator for CreatePermissionRequest.
/// </summary>
public class CreatePermissionRequestValidator : AbstractValidator<CreatePermissionRequest>
{
    public CreatePermissionRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters");

        RuleFor(x => x.Resource)
            .NotEmpty().WithMessage("Resource is required")
            .MaximumLength(200).WithMessage("Resource must not exceed 200 characters");

        RuleFor(x => x.Action)
            .NotEmpty().WithMessage("Action is required")
            .MaximumLength(200).WithMessage("Action must not exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));
    }
}
