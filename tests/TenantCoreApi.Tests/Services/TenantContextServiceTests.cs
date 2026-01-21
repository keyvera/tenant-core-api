using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using TenantCoreApi.Infrastructure.Services;
using Xunit;

namespace TenantCoreApi.Tests.Services;

/// <summary>
/// Unit tests for TenantContextService.
/// Tests tenant context extraction from HttpContext including edge cases.
/// </summary>
public class TenantContextServiceTests
{
    private readonly Mock<IHttpContextAccessor> _httpContextAccessorMock;
    private readonly TenantContextService _service;

    public TenantContextServiceTests()
    {
        _httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        _service = new TenantContextService(_httpContextAccessorMock.Object);
    }

    #region TenantId Tests

    /// <summary>
    /// Test: Should successfully extract TenantId from HttpContext.
    /// Expected: TenantId is returned correctly.
    /// </summary>
    [Fact]
    public void TenantId_WithValidTenantIdInContext_ShouldReturnTenantId()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext();
        httpContext.Items["TenantId"] = tenantId.ToString();

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.TenantId;

        // Assert
        result.Should().Be(tenantId);
    }

    /// <summary>
    /// Test: Should throw InvalidOperationException when TenantId is not in context.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public void TenantId_WhenNotInContext_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act & Assert
        var act = () => _ = _service.TenantId;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TenantId is required*");
    }

    /// <summary>
    /// Test: Should throw InvalidOperationException when HttpContext is null.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public void TenantId_WhenHttpContextIsNull_ShouldThrowInvalidOperationException()
    {
        // Arrange
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns((HttpContext?)null);

        // Act & Assert
        var act = () => _ = _service.TenantId;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TenantId is required*");
    }

    /// <summary>
    /// Test: Should throw InvalidOperationException when TenantId is invalid format.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public void TenantId_WithInvalidFormat_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Items["TenantId"] = "invalid-guid-format";

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act & Assert
        var act = () => _ = _service.TenantId;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TenantId is required*");
    }

    #endregion

    #region UserId Tests

    /// <summary>
    /// Test: Should successfully extract UserId from HttpContext.
    /// Expected: UserId is returned correctly.
    /// </summary>
    [Fact]
    public void UserId_WithValidUserIdInContext_ShouldReturnUserId()
    {
        // Arrange
        var userId = "user-id-123";
        var httpContext = new DefaultHttpContext();
        httpContext.Items["UserId"] = userId;

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.UserId;

        // Assert
        result.Should().Be(userId);
    }

    /// <summary>
    /// Test: Should throw InvalidOperationException when UserId is not in context.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public void UserId_WhenNotInContext_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act & Assert
        var act = () => _ = _service.UserId;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*UserId is required*");
    }

    #endregion

    #region UserEmail Tests

    /// <summary>
    /// Test: Should successfully extract UserEmail from HttpContext.
    /// Expected: UserEmail is returned correctly.
    /// </summary>
    [Fact]
    public void UserEmail_WithValidUserEmailInContext_ShouldReturnUserEmail()
    {
        // Arrange
        var userEmail = "user@test.com";
        var httpContext = new DefaultHttpContext();
        httpContext.Items["UserEmail"] = userEmail;

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.UserEmail;

        // Assert
        result.Should().Be(userEmail);
    }

    /// <summary>
    /// Test: Should return empty string when UserEmail is not in context.
    /// Expected: Empty string is returned.
    /// </summary>
    [Fact]
    public void UserEmail_WhenNotInContext_ShouldReturnEmptyString()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.UserEmail;

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region Teams Tests

    /// <summary>
    /// Test: Should successfully extract Teams from HttpContext.
    /// Expected: Teams list is returned correctly.
    /// </summary>
    [Fact]
    public void Teams_WithValidTeamsInContext_ShouldReturnTeams()
    {
        // Arrange
        var teams = "team1,team2,team3";
        var httpContext = new DefaultHttpContext();
        httpContext.Items["Teams"] = teams;

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.Teams;

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain("team1");
        result.Should().Contain("team2");
        result.Should().Contain("team3");
    }

    /// <summary>
    /// Test: Should return empty list when Teams is not in context.
    /// Expected: Empty list is returned.
    /// </summary>
    [Fact]
    public void Teams_WhenNotInContext_ShouldReturnEmptyList()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.Teams;

        // Assert
        result.Should().BeEmpty();
    }

    /// <summary>
    /// Test: Should handle empty teams string gracefully.
    /// Expected: Empty list is returned.
    /// </summary>
    [Fact]
    public void Teams_WithEmptyString_ShouldReturnEmptyList()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Items["Teams"] = "";

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.Teams;

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region IsAuthenticated Tests

    /// <summary>
    /// Test: Should return true when user is authenticated.
    /// Expected: IsAuthenticated returns true.
    /// </summary>
    [Fact]
    public void IsAuthenticated_WhenUserIsAuthenticated_ShouldReturnTrue()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var identity = new System.Security.Claims.ClaimsIdentity(new[]
        {
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "test")
        }, "test");
        httpContext.User = new System.Security.Claims.ClaimsPrincipal(identity);

        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.IsAuthenticated;

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when user is not authenticated.
    /// Expected: IsAuthenticated returns false.
    /// </summary>
    [Fact]
    public void IsAuthenticated_WhenUserIsNotAuthenticated_ShouldReturnFalse()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.IsAuthenticated;

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when HttpContext is null.
    /// Expected: IsAuthenticated returns false.
    /// </summary>
    [Fact]
    public void IsAuthenticated_WhenHttpContextIsNull_ShouldReturnFalse()
    {
        // Arrange
        _httpContextAccessorMock.Setup(x => x.HttpContext).Returns((HttpContext?)null);

        // Act
        var result = _service.IsAuthenticated;

        // Assert
        result.Should().BeFalse();
    }

    #endregion
}
