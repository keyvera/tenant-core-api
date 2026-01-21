using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Additional tests for OnboardTenantRequestValidator to verify maximum length validation for AdminFirstName and AdminLastName.
/// </summary>
public class OnboardTenantRequestValidatorMaxLengthTests
{
    private readonly OnboardTenantRequestValidator _validator;

    public OnboardTenantRequestValidatorMaxLengthTests()
    {
        _validator = new OnboardTenantRequestValidator();
    }

    /// <summary>
    /// Test: Should pass validation when AdminFirstName is within maximum length.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidAdminFirstNameLength_ShouldPass()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = new string('A', 100), // Exactly 100 characters
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should fail validation when AdminFirstName exceeds maximum length.
    /// Expected: Validation fails with maximum length error.
    /// </summary>
    [Fact]
    public void Validate_WithAdminFirstNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = new string('A', 101), // Exceeds 100 characters
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminFirstName" && e.ErrorMessage.Contains("must not exceed 100 characters"));
    }

    /// <summary>
    /// Test: Should pass validation when AdminLastName is within maximum length.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidAdminLastNameLength_ShouldPass()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = new string('B', 100) // Exactly 100 characters
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should fail validation when AdminLastName exceeds maximum length.
    /// Expected: Validation fails with maximum length error.
    /// </summary>
    [Fact]
    public void Validate_WithAdminLastNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = new string('B', 101) // Exceeds 100 characters
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminLastName" && e.ErrorMessage.Contains("must not exceed 100 characters"));
    }

    /// <summary>
    /// Test: Should pass validation when AdminFirstName is null or empty.
    /// Expected: Validation succeeds (optional field).
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_WithNullOrEmptyAdminFirstName_ShouldPass(string? firstName)
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = firstName,
            AdminLastName = "User"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
