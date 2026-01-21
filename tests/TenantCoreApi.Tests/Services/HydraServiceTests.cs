using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;
using System.Text.Json;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Services.Hydra;
using Xunit;

namespace TenantCoreApi.Tests.Services;

/// <summary>
/// Unit tests for HydraService.
/// Tests Hydra integration including token introspection and JWT validation.
/// </summary>
public class HydraServiceTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Mock<ILogger<HydraService>> _loggerMock;
    private readonly HydraService _service;

    public HydraServiceTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("http://hydra:4445")
        };
        _loggerMock = new Mock<ILogger<HydraService>>();
        _service = new HydraService(_httpClient, _loggerMock.Object);
    }

    #region IntrospectTokenAsync Tests

    /// <summary>
    /// Test: Should successfully introspect an active token.
    /// Expected: TokenIntrospectionResult with Active=true is returned.
    /// </summary>
    [Fact]
    public async Task IntrospectTokenAsync_WithActiveToken_ShouldReturnActiveResult()
    {
        // Arrange
        var token = "valid-token";
        var introspectionResult = new TokenIntrospectionResult
        {
            Active = true,
            Sub = "user-123"
        };

        var responseContent = JsonSerializer.Serialize(introspectionResult, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri!.ToString().Contains("/oauth2/introspect")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.IntrospectTokenAsync(token, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Active.Should().BeTrue();
        result.Sub.Should().Be("user-123");
    }

    /// <summary>
    /// Test: Should return null when token is unauthorized.
    /// Expected: Null is returned for 401 Unauthorized response.
    /// </summary>
    [Fact]
    public async Task IntrospectTokenAsync_WhenUnauthorized_ShouldReturnNull()
    {
        // Arrange
        var token = "invalid-token";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.Unauthorized);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.IntrospectTokenAsync(token, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should return inactive result for inactive token.
    /// Expected: TokenIntrospectionResult with Active=false is returned.
    /// </summary>
    [Fact]
    public async Task IntrospectTokenAsync_WithInactiveToken_ShouldReturnInactiveResult()
    {
        // Arrange
        var token = "expired-token";
        var introspectionResult = new TokenIntrospectionResult
        {
            Active = false
        };

        var responseContent = JsonSerializer.Serialize(introspectionResult, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.IntrospectTokenAsync(token, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Active.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task IntrospectTokenAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var token = "test-token";
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        // HttpClient throws TaskCanceledException when cancelled, which inherits from OperationCanceledException
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => 
            _service.IntrospectTokenAsync(token, cancellationTokenSource.Token));
    }

    #endregion

    #region ValidateJwtAsync Tests

    /// <summary>
    /// Test: Should return true when JWT is valid and active.
    /// Expected: True is returned.
    /// </summary>
    [Fact]
    public async Task ValidateJwtAsync_WithValidActiveToken_ShouldReturnTrue()
    {
        // Arrange
        var token = "valid-jwt-token";
        var introspectionResult = new TokenIntrospectionResult
        {
            Active = true
        };

        var responseContent = JsonSerializer.Serialize(introspectionResult, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.ValidateJwtAsync(token, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when JWT is invalid or inactive.
    /// Expected: False is returned.
    /// </summary>
    [Fact]
    public async Task ValidateJwtAsync_WithInvalidToken_ShouldReturnFalse()
    {
        // Arrange
        var token = "invalid-jwt-token";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.Unauthorized);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.ValidateJwtAsync(token, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when exception occurs during validation.
    /// Expected: False is returned and exception is logged.
    /// </summary>
    [Fact]
    public async Task ValidateJwtAsync_WhenExceptionOccurs_ShouldReturnFalse()
    {
        // Arrange
        var token = "test-token";

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _service.ValidateJwtAsync(token, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    #endregion
}
