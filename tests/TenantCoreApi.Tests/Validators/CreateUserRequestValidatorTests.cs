using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for CreateUserRequestValidator.
/// Tests all validation rules including required fields, format validation, and length constraints.
/// </summary>
public class CreateUserRequestValidatorTests
{
    private readonly CreateUserRequestValidator _validator;

    public CreateUserRequestValidatorTests()
    {
        _validator = new CreateUserRequestValidator();
    }

    #region Email Validation

    /// <summary>
    /// Test: Should pass validation when email is valid.
    /// Expected: Validation succeeds.
    /// </summary>
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("test.user@example.co.uk")]
    [InlineData("user+tag@example.com")]
    [InlineData("user123@example-domain.com")]
    public void Validate_WithValidEmail_ShouldPass(string email)
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = email,
            Password = "SecurePass123!"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Email");
    }

    /// <summary>
    /// Test: Should fail validation when email is empty.
    /// Expected: Validation fails with "Email is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyEmail_ShouldFail()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "",
            Password = "SecurePass123!"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when email is null.
    /// Expected: Validation fails with "Email is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithNullEmail_ShouldFail()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = null!,
            Password = "SecurePass123!"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when email format is invalid.
    /// Expected: Validation fails with "Invalid email format" error.
    /// </summary>
    [Theory]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    public void Validate_WithInvalidEmailFormat_ShouldFail(string email)
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = email,
            Password = "SecurePass123!"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email" && e.ErrorMessage.Contains("email format"));
    }

    /// <summary>
    /// Test: Should fail validation when email exceeds maximum length.
    /// Expected: Validation fails with "Email must not exceed 320 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmailExceedingMaxLength_ShouldFail()
    {
        // Arrange
        // Create an email that definitely exceeds 320 characters (local part + @ + domain)
        var longLocalPart = new string('a', 300);
        var longDomain = new string('b', 20) + ".com";
        var longEmail = longLocalPart + "@" + longDomain; // Total exceeds 320 characters
        var request = new CreateUserRequest
        {
            Email = longEmail,
            Password = "SecurePass123!"
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email");
    }

    #endregion

    #region Password Validation

    /// <summary>
    /// Test: Should pass validation when password meets requirements.
    /// Expected: Validation succeeds.
    /// </summary>
    [Theory]
    [InlineData("SecurePass123!")]
    [InlineData("VeryLongPassword123!@#")]
    [InlineData("Min8Chars")]
    public void Validate_WithValidPassword_ShouldPass(string password)
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = password
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Password");
    }

    /// <summary>
    /// Test: Should fail validation when password is empty.
    /// Expected: Validation fails with "Password is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyPassword_ShouldFail()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = ""
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when password is too short.
    /// Expected: Validation fails with "Password must be at least 8 characters long" error.
    /// </summary>
    [Theory]
    [InlineData("short")]
    [InlineData("7chars")]
    [InlineData("")]
    public void Validate_WithShortPassword_ShouldFail(string password)
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = password
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage.Contains("8 characters"));
    }

    /// <summary>
    /// Test: Should fail validation when password exceeds maximum length.
    /// Expected: Validation fails with "Password must not exceed 100 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithPasswordExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longPassword = new string('a', 101); // Exceeds 100 characters
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = longPassword
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage.Contains("100 characters"));
    }

    #endregion

    #region FirstName Validation

    /// <summary>
    /// Test: Should pass validation when FirstName is within length limit.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidFirstName_ShouldPass()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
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
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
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
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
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
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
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
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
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
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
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
        var request = new CreateUserRequest
        {
            Email = "user@example.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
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
        var request = new CreateUserRequest
        {
            Email = "invalid-email",
            Password = "short",
            FirstName = new string('A', 101),
            LastName = new string('B', 101)
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCountGreaterThan(1);
        result.Errors.Should().Contain(e => e.PropertyName == "Email");
        result.Errors.Should().Contain(e => e.PropertyName == "Password");
        result.Errors.Should().Contain(e => e.PropertyName == "FirstName");
        result.Errors.Should().Contain(e => e.PropertyName == "LastName");
    }

    #endregion
}
