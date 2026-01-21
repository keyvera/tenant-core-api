using FluentAssertions;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Validators;
using Xunit;

namespace TenantCoreApi.Tests.Validators;

/// <summary>
/// Unit tests for AssignRoleRequestValidator.
/// Tests all validation rules including RoleId requirement and mutual exclusivity of UserId and TeamId.
/// </summary>
public class AssignRoleRequestValidatorTests
{
    private readonly AssignRoleRequestValidator _validator;

    public AssignRoleRequestValidatorTests()
    {
        _validator = new AssignRoleRequestValidator();
    }

    #region RoleId Validation

    /// <summary>
    /// Test: Should pass validation when RoleId is valid.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithValidRoleId_ShouldPass()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            TeamId = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.PropertyName == "RoleId");
    }

    /// <summary>
    /// Test: Should fail validation when RoleId is empty.
    /// Expected: Validation fails with "Role ID is required" error.
    /// </summary>
    [Fact]
    public void Validate_WithEmptyRoleId_ShouldFail()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.Empty,
            UserId = Guid.NewGuid(),
            TeamId = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "RoleId" && e.ErrorMessage.Contains("required"));
    }

    #endregion

    #region UserId/TeamId Mutual Exclusivity

    /// <summary>
    /// Test: Should pass validation when only UserId is provided.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithOnlyUserId_ShouldPass()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            TeamId = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should pass validation when only TeamId is provided.
    /// Expected: Validation succeeds.
    /// </summary>
    [Fact]
    public void Validate_WithOnlyTeamId_ShouldPass()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = null,
            TeamId = Guid.NewGuid()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should fail validation when both UserId and TeamId are provided.
    /// Expected: Validation fails with "Cannot specify both UserId and TeamId" error.
    /// </summary>
    [Fact]
    public void Validate_WithBothUserIdAndTeamId_ShouldFail()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            TeamId = Guid.NewGuid()
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("both UserId and TeamId"));
    }

    /// <summary>
    /// Test: Should fail validation when neither UserId nor TeamId is provided.
    /// Expected: Validation fails with "Either UserId or TeamId must be provided" error.
    /// </summary>
    [Fact]
    public void Validate_WithNeitherUserIdNorTeamId_ShouldFail()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = null,
            TeamId = null
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Either UserId or TeamId"));
    }

    #endregion
}
