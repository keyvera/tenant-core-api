using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using TenantCoreApi.Api.Middleware;
using Xunit;

namespace TenantCoreApi.Tests.Middleware;

/// <summary>
/// Unit tests to verify correlation IDs are added to all response headers.
/// This addresses the security requirement that all responses include correlation IDs.
/// </summary>
public class CorrelationIdMiddlewareHeaderTests
{
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly CorrelationIdMiddleware _middleware;
    private readonly DefaultHttpContext _httpContext;

    public CorrelationIdMiddlewareHeaderTests()
    {
        _nextMock = new Mock<RequestDelegate>();
        _middleware = new CorrelationIdMiddleware(_nextMock.Object);
        _httpContext = new DefaultHttpContext();
        _httpContext.Response.Body = new MemoryStream();
    }

    /// <summary>
    /// Test: Should add correlation ID to response headers when not present in request.
    /// Expected: X-Correlation-Id header is present in response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenNoCorrelationIdInRequest_ShouldAddToResponseHeaders()
    {
        // Arrange
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Headers.Should().ContainKey("X-Correlation-Id");
        _httpContext.Response.Headers["X-Correlation-Id"].ToString().Should().NotBeEmpty();
    }

    /// <summary>
    /// Test: Should use correlation ID from request header and add to response.
    /// Expected: Same correlation ID is in both request and response headers.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenCorrelationIdInRequest_ShouldAddToResponseHeaders()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();
        _httpContext.Request.Headers["X-Correlation-Id"] = correlationId;
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Headers.Should().ContainKey("X-Correlation-Id");
        _httpContext.Response.Headers["X-Correlation-Id"].ToString().Should().Be(correlationId);
    }

    /// <summary>
    /// Test: Should store correlation ID in HttpContext.Items for use by other middleware.
    /// Expected: CorrelationId is available in HttpContext.Items.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ShouldStoreCorrelationIdInHttpContextItems()
    {
        // Arrange
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Items.Should().ContainKey("CorrelationId");
        _httpContext.Items["CorrelationId"].Should().NotBeNull();
    }

    /// <summary>
    /// Test: Should ensure correlation ID is present in all responses, not just errors.
    /// Expected: Correlation ID header is set before calling next middleware.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ShouldSetCorrelationIdBeforeNextMiddleware()
    {
        // Arrange
        string? correlationIdBeforeNext = null;
        _nextMock.Setup(x => x(It.IsAny<HttpContext>()))
            .Callback<HttpContext>(ctx =>
            {
                correlationIdBeforeNext = ctx.Response.Headers["X-Correlation-Id"].ToString();
            })
            .Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        correlationIdBeforeNext.Should().NotBeNullOrEmpty();
        _httpContext.Response.Headers["X-Correlation-Id"].ToString().Should().Be(correlationIdBeforeNext);
    }
}
