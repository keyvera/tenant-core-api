using FluentValidation;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Validators;

/// <summary>
/// Validator for AssignRoleRequest.
/// </summary>
public class AssignRoleRequestValidator : AbstractValidator<AssignRoleRequest>
{
    public AssignRoleRequestValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty().WithMessage("Role ID is required");

        RuleFor(x => x)
            .Must(x => x.UserId.HasValue || x.TeamId.HasValue)
            .WithMessage("Either UserId or TeamId must be provided")
            .Must(x => !(x.UserId.HasValue && x.TeamId.HasValue))
            .WithMessage("Cannot specify both UserId and TeamId");
    }
}
