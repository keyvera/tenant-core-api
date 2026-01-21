using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using TenantCoreApi.Infrastructure.Services;
using Xunit;

namespace TenantCoreApi.Tests.Services;

/// <summary>
/// Unit tests for JwksService.
/// Tests JWKS fetching, caching, and signing key resolution.
/// </summary>
public class JwksServiceTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Mock<IMemoryCache> _cacheMock;
    private readonly Mock<ILogger<JwksService>> _loggerMock;
    private readonly JwksService _service;
    private readonly MemoryCache _realCache;

    public JwksServiceTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("http://localhost:4434")
        };
        
        _cacheMock = new Mock<IMemoryCache>();
        _realCache = new MemoryCache(new MemoryCacheOptions());
        _loggerMock = new Mock<ILogger<JwksService>>();
        
        _service = new JwksService(_httpClient, _realCache, _loggerMock.Object);
    }

    /// <summary>
    /// Test: Should successfully fetch JWKS from Kratos.
    /// Expected: JWKS is returned and cached.
    /// </summary>
    [Fact]
    public async Task GetJwksAsync_WithValidResponse_ShouldReturnJwks()
    {
        // Arrange
        var jwksJson = @"{
            ""keys"": [
                {
                    ""kid"": ""test-key-id"",
                    ""kty"": ""RSA"",
                    ""use"": ""sig"",
                    ""n"": ""test-n-value"",
                    ""e"": ""AQAB""
                }
            ]
        }";

        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jwksJson, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.GetJwksAsync("http://localhost:4434", CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Keys.Should().HaveCount(1);
    }

    /// <summary>
    /// Test: Should return cached JWKS on subsequent calls.
    /// Expected: Second call returns cached JWKS without HTTP request.
    /// </summary>
    [Fact]
    public async Task GetJwksAsync_OnSecondCall_ShouldReturnCachedJwks()
    {
        // Arrange
        var jwksJson = @"{
            ""keys"": [
                {
                    ""kid"": ""test-key-id"",
                    ""kty"": ""RSA"",
                    ""use"": ""sig"",
                    ""n"": ""test-n-value"",
                    ""e"": ""AQAB""
                }
            ]
        }";

        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jwksJson, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act - First call
        var firstResult = await _service.GetJwksAsync("http://localhost:4434", CancellationToken.None);
        
        // Second call should use cache
        var secondResult = await _service.GetJwksAsync("http://localhost:4434", CancellationToken.None);

        // Assert
        firstResult.Should().NotBeNull();
        secondResult.Should().NotBeNull();
        // Verify HTTP was called only once (second call uses cache)
        _httpMessageHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }
}
