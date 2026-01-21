using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using TenantCoreApi.Api.Middleware;
using Xunit;

namespace TenantCoreApi.Tests.Middleware;

/// <summary>
/// Unit tests for CorrelationIdMiddleware.
/// Tests correlation ID generation, forwarding, and storage.
/// </summary>
public class CorrelationIdMiddlewareTests
{
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly CorrelationIdMiddleware _middleware;
    private readonly DefaultHttpContext _httpContext;

    public CorrelationIdMiddlewareTests()
    {
        _nextMock = new Mock<RequestDelegate>();
        _middleware = new CorrelationIdMiddleware(_nextMock.Object);
        _httpContext = new DefaultHttpContext();
    }

    #region Correlation ID Generation Tests

    /// <summary>
    /// Test: Should generate new correlation ID when not provided in request.
    /// Expected: New correlation ID is generated and added to response headers and context.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenNoCorrelationIdInRequest_ShouldGenerateNewId()
    {
        // Arrange
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Headers["X-Correlation-Id"].Should().NotBeEmpty();
        _httpContext.Items["CorrelationId"].Should().NotBeNull();
        _httpContext.Items["CorrelationId"]!.ToString().Should().Be(_httpContext.Response.Headers["X-Correlation-Id"].ToString());
    }

    /// <summary>
    /// Test: Should use correlation ID from request header when provided.
    /// Expected: Existing correlation ID is used and added to response headers.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenCorrelationIdInRequest_ShouldUseExistingId()
    {
        // Arrange
        var existingCorrelationId = Guid.NewGuid().ToString();
        _httpContext.Request.Headers["X-Correlation-Id"] = existingCorrelationId;
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Headers["X-Correlation-Id"].FirstOrDefault().Should().Be(existingCorrelationId);
        _httpContext.Items["CorrelationId"].Should().Be(existingCorrelationId);
    }

    /// <summary>
    /// Test: Should call next middleware.
    /// Expected: Next middleware is called.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ShouldCallNextMiddleware()
    {
        // Arrange
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _nextMock.Verify(x => x(_httpContext), Times.Once);
    }

    #endregion
}
