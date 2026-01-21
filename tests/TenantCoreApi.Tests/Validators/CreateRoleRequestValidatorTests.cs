using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for CreateRoleRequestValidator.
/// Tests all validation rules including required fields and length constraints.
/// </summary>
public class CreateRoleRequestValidatorTests
{
    private readonly CreateRoleRequestValidator _validator;

    public CreateRoleRequestValidatorTests()
    {
        _validator = new CreateRoleRequestValidator();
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
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = "Test Description",
            PermissionIds = new List<Guid>()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "Name");
    }

    /// <summary>
    /// Test: Should fail validation when name is empty.
    /// Expected: Validation fails with "Role name is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyName_ShouldFail()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "",
            Description = "Test Description",
            PermissionIds = new List<Guid>()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name" && e.ErrorMessage.Contains("required"));
    }

    /// <summary>
    /// Test: Should fail validation when name exceeds maximum length.
    /// Expected: Validation fails with "Role name must not exceed 200 characters" error.
    /// </summary>
    [Fact]
    public void Validate_WithNameExceedingMaxLength_ShouldFail()
    {
        // Arrange
        var longName = new string('A', 201); // Exceeds 200 characters
        var request = new CreateRoleRequest
        {
            Name = longName,
            Description = "Test Description",
            PermissionIds = new List<Guid>()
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
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = "Test Description",
            PermissionIds = new List<Guid>()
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
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = null,
            PermissionIds = new List<Guid>()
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
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = longDescription,
            PermissionIds = new List<Guid>()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description" && e.ErrorMessage.Contains("1000 characters"));
    }

    #endregion

    #region PermissionIds Validation

    /// <summary>
    /// Test: Should pass validation when PermissionIds is not null.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithNotNullPermissionIds_ShouldPass()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = "Test Description",
            PermissionIds = new List<Guid>()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "PermissionIds");
    }

    /// <summary>
    /// Test: Should fail validation when PermissionIds is null.
    /// Expected: Validation fails with "Permission IDs cannot be null" error.
    /// </summary>
    [Fact]
    public void Validate_WithNullPermissionIds_ShouldFail()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = "Test Description",
            PermissionIds = null!
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "PermissionIds" && e.ErrorMessage.Contains("cannot be null"));
    }

    #endregion
}
