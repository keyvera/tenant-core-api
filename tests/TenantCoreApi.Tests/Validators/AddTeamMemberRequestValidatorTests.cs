using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for AddTeamMemberRequestValidator.
/// Tests all validation rules including required UserId field.
/// </summary>
public class AddTeamMemberRequestValidatorTests
{
    private readonly AddTeamMemberRequestValidator _validator;

    public AddTeamMemberRequestValidatorTests()
    {
        _validator = new AddTeamMemberRequestValidator();
    }

    #region UserId Validation

    /// <summary>
    /// Test: Should pass validation when UserId is valid.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidUserId_ShouldPass()
    {
        // Arrange
        var request = new AddTeamMemberRequest
        {
            UserId = Guid.NewGuid()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "UserId");
    }

    /// <summary>
    /// Test: Should fail validation when UserId is empty.
    /// Expected: Validation fails with "User ID is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyUserId_ShouldFail()
    {
        // Arrange
        var request = new AddTeamMemberRequest
        {
            UserId = Guid.Empty
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "UserId" && e.ErrorMessage.Contains("required"));
    }

    #endregion
}
