using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for OnboardTenantRequestValidator.
/// Tests all validation rules including required fields, format validation, and length constraints.
/// </summary>
public class OnboardTenantRequestValidatorTests
{
    private readonly OnboardTenantRequestValidator _validator;

    public OnboardTenantRequestValidatorTests()
    {
        _validator = new OnboardTenantRequestValidator();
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
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Name");
    }

    /// <summary>
    /// Test: Should fail validation when name is empty.
    /// Expected: Validation fails with "Tenant name is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyName_ShouldFail()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when name exceeds maximum length.
    /// Expected: Validation fails with "Tenant name must not exceed 200 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longName = new string('A', 201); // Exceeds 200 characters
        var request = new OnboardTenantRequest
        {
            Name = longName,
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name" && e.ErrorMessage.Contains("200 characters"));
    }

    #endregion

    #region AdminEmail Validation

    /// <summary>
    /// Test: Should pass validation when admin email is valid.
    /// Expected: Validation succeeds.
    /// </summary>
    [Theory]
    [InlineData("admin@test.com")]
    [InlineData("admin.user@example.co.uk")]
    public void Validate_WithValidAdminEmail_ShouldPass(string email)
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = email,
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "AdminEmail");
    }

    /// <summary>
    /// Test: Should fail validation when admin email is empty.
    /// Expected: Validation fails with "Admin email is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyAdminEmail_ShouldFail()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminEmail" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when admin email format is invalid.
    /// Expected: Validation fails with "Invalid email format" error.
    /// </summary>
    [Theory]
    [InlineData("invalid-email")]
    [InlineData("@test.com")]
    [InlineData("admin@")]
    public void Validate_WithInvalidAdminEmailFormat_ShouldFail(string email)
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = email,
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminEmail");
    }

    #endregion

    #region AdminPassword Validation

    /// <summary>
    /// Test: Should pass validation when admin password meets requirements.
    /// Expected: Validation succeeds.
    /// </summary>
    [Theory]
    [InlineData("SecurePass123!")]
    [InlineData("VeryLongPassword123!@#")]
    [InlineData("Min8Chars")]
    public void Validate_WithValidAdminPassword_ShouldPass(string password)
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = password,
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "AdminPassword");
    }

    /// <summary>
    /// Test: Should fail validation when admin password is empty.
    /// Expected: Validation fails with "Admin password is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyAdminPassword_ShouldFail()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminPassword" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when admin password is too short.
    /// Expected: Validation fails with "Password must be at least 8 characters long" error.
    /// </summary>
    [Theory]
    [InlineData("short")]
    [InlineData("7chars")]
    public void Validate_WithShortAdminPassword_ShouldFail(string password)
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = password,
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminPassword" && e.ErrorMessage.Contains("8 characters"));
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
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            Description = "Test Description",
            Domain = "test.com",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// Test: Should fail validation with multiple errors when multiple fields are invalid.
    /// Expected: Validation fails with multiple error messages.
    /// </summary>
    [Fact]
    public void Validate_WithMultipleInvalidFields_ShouldFailWithMultipleErrors()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "",
            AdminEmail = "invalid-email",
            AdminPassword = "short"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCountGreaterThan(1);
        result.Errors.Should().Contain(e => e.PropertyName == "Name");
        result.Errors.Should().Contain(e => e.PropertyName == "AdminEmail");
        result.Errors.Should().Contain(e => e.PropertyName == "AdminPassword");
    }

    #endregion
}
