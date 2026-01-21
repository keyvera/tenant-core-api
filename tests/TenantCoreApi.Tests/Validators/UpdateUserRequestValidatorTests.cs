using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for UpdateUserRequestValidator.
/// Tests all validation rules including length constraints for optional fields.
/// </summary>
public class UpdateUserRequestValidatorTests
{
    private readonly UpdateUserRequestValidator _validator;

    public UpdateUserRequestValidatorTests()
    {
        _validator = new UpdateUserRequestValidator();
    }

    #region FirstName Validation

    /// <summary>
    /// Test: Should pass validation when FirstName is within length limit.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidFirstName_ShouldPass()
    {
        // Arrange
        var request = new UpdateUserRequest
        {
            FirstName = "John"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "FirstName");
    }

    /// <summary>
    /// Test: Should pass validation when FirstName is null (optional field).
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithNullFirstName_ShouldPass()
    {
        // Arrange
        var request = new UpdateUserRequest
        {
            FirstName = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "FirstName");
    }

    /// <summary>
    /// Test: Should fail validation when FirstName exceeds maximum length.
    /// Expected: Validation fails with "First name must not exceed 100 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithFirstNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longFirstName = new string('A', 101); // Exceeds 100 characters
        var request = new UpdateUserRequest
        {
            FirstName = longFirstName
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "FirstName" && e.ErrorMessage.Contains("100 characters"));
    }

    #endregion

    #region LastName Validation

    /// <summary>
    /// Test: Should pass validation when LastName is within length limit.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidLastName_ShouldPass()
    {
        // Arrange
        var request = new UpdateUserRequest
        {
            LastName = "Doe"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "LastName");
    }

    /// <summary>
    /// Test: Should pass validation when LastName is null (optional field).
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithNullLastName_ShouldPass()
    {
        // Arrange
        var request = new UpdateUserRequest
        {
            LastName = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "LastName");
    }

    /// <summary>
    /// Test: Should fail validation when LastName exceeds maximum length.
    /// Expected: Validation fails with "Last name must not exceed 100 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithLastNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longLastName = new string('B', 101); // Exceeds 100 characters
        var request = new UpdateUserRequest
        {
            LastName = longLastName
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "LastName" && e.ErrorMessage.Contains("100 characters"));
    }

    #endregion

    #region Combined Validation

    /// <summary>
    /// Test: Should pass validation when all fields are valid.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithAllValidFields_ShouldPass()
    {
        // Arrange
        var request = new UpdateUserRequest
        {
            FirstName = "John",
            LastName = "Doe",
            IsActive = true
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// Test: Should pass validation when all fields are null (all optional).
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithAllNullFields_ShouldPass()
    {
        // Arrange
        var request = new UpdateUserRequest
        {
            FirstName = null,
            LastName = null,
            IsActive = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    #endregion
}
