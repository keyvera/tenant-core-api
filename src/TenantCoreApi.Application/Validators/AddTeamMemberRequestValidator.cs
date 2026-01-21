using FluentValidation;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Validators;

/// <summary>
/// Validator for AddTeamMemberRequest.
/// </summary>
public class AddTeamMemberRequestValidator : AbstractValidator<AddTeamMemberRequest>
{
    public AddTeamMemberRequestValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}
