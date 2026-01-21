using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Api.Middleware;
using Xunit;

namespace TenantCoreApi.Tests.Middleware;

/// <summary>
/// Unit tests for RateLimitingMiddleware.
/// Tests rate limiting functionality including per-minute and per-hour limits.
/// </summary>
public class RateLimitingMiddlewareTests
{
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly Mock<ILogger<RateLimitingMiddleware>> _loggerMock;
    private readonly RateLimitingMiddleware _middleware;
    private readonly DefaultHttpContext _httpContext;

    public RateLimitingMiddlewareTests()
    {
        _nextMock = new Mock<RequestDelegate>();
        _loggerMock = new Mock<ILogger<RateLimitingMiddleware>>();
        
        _middleware = new RateLimitingMiddleware(
            _nextMock.Object,
            _loggerMock.Object);
        
        _httpContext = new DefaultHttpContext();
        _httpContext.Response.Body = new MemoryStream();
        _httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");
    }

    /// <summary>
    /// Test: Should allow requests under the rate limit.
    /// Expected: Request proceeds normally.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WithRequestsUnderLimit_ShouldAllowRequest()
    {
        // Arrange
        _httpContext.Request.Path = "/api/v1/users";
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be(200);
        _nextMock.Verify(x => x(_httpContext), Times.Once);
    }

    /// <summary>
    /// Test: Should skip rate limiting for public endpoints.
    /// Expected: Request proceeds without rate limit check.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ForPublicEndpoint_ShouldSkipRateLimiting()
    {
        // Arrange
        _httpContext.Request.Path = "/api/v1/tenants/onboard";
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _nextMock.Verify(x => x(_httpContext), Times.Once);
    }

    /// <summary>
    /// Test: Should return 429 when rate limit is exceeded.
    /// Expected: 429 Too Many Requests response with Retry-After header.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenRateLimitExceeded_ShouldReturn429()
    {
        // Arrange
        // Use a unique IP address with a random component to isolate this test from other tests
        // (since the rate limit store is static and shared across tests)
        var random = new Random();
        var uniqueTestIp = System.Net.IPAddress.Parse($"192.168.{random.Next(1, 255)}.{random.Next(1, 255)}");
        var sharedNextMock = new Mock<RequestDelegate>();
        sharedNextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);
        var sharedMiddleware = new RateLimitingMiddleware(sharedNextMock.Object, _loggerMock.Object);
        
        // Make requests up to the limit - all should pass
        // The check is "Count >= MaxRequestsPerMinute" (100), so:
        // - Request 1-100: Count is 0-99 when checked, all pass (99 < 100)
        // - Request 101: Count is 100 when checked, blocked (100 >= 100)
        int passedRequests = 0;
        int blockedRequests = 0;
        
        for (int i = 0; i < 101; i++)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.Connection.RemoteIpAddress = uniqueTestIp;
            context.Request.Path = "/api/v1/users";
            await sharedMiddleware.InvokeAsync(context);
            
            if (context.Response.StatusCode == 429)
            {
                blockedRequests++;
                // The first blocked request should be the 101st
                if (blockedRequests == 1)
                {
                    i.Should().Be(100, "The first blocked request should be the 101st (0-indexed: 100)");
                    context.Response.Headers.Should().ContainKey("Retry-After");
                }
            }
            else
            {
                passedRequests++;
            }
        }

        // Assert
        passedRequests.Should().Be(100, "Exactly 100 requests should pass");
        blockedRequests.Should().Be(1, "Exactly 1 request (the 101st) should be blocked");
        sharedNextMock.Verify(x => x(It.IsAny<HttpContext>()), Times.Exactly(100), "Next middleware should be called exactly 100 times");
    }
}
