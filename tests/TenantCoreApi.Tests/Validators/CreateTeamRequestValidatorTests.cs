using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for CreateTeamRequestValidator.
/// Tests all validation rules including required fields and length constraints.
/// </summary>
public class CreateTeamRequestValidatorTests
{
    private readonly CreateTeamRequestValidator _validator;

    public CreateTeamRequestValidatorTests()
    {
        _validator = new CreateTeamRequestValidator();
    }

    #region Name Validation

    /// <summary>
    /// Test: Should pass validation when name is valid.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidName_ShouldPass()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = "Test Description"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Name");
    }

    /// <summary>
    /// Test: Should fail validation when name is empty.
    /// Expected: Validation fails with "Team name is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyName_ShouldFail()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "",
            Description = "Test Description"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when name exceeds maximum length.
    /// Expected: Validation fails with "Team name must not exceed 200 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longName = new string('A', 201); // Exceeds 200 characters
        var request = new CreateTeamRequest
        {
            Name = longName,
            Description = "Test Description"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name" && e.ErrorMessage.Contains("200 characters"));
    }

    #endregion

    #region Description Validation

    /// <summary>
    /// Test: Should pass validation when description is within length limit.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidDescription_ShouldPass()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = "Test Description"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Description");
    }

    /// <summary>
    /// Test: Should pass validation when description is null (optional field).
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithNullDescription_ShouldPass()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Description");
    }

    /// <summary>
    /// Test: Should fail validation when description exceeds maximum length.
    /// Expected: Validation fails with "Description must not exceed 1000 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithDescriptionExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longDescription = new string('A', 1001); // Exceeds 1000 characters
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = longDescription
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description" && e.ErrorMessage.Contains("1000 characters"));
    }

    #endregion
}
