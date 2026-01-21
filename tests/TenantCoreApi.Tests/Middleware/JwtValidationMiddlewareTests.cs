using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TenantCoreApi.Api.Middleware;
using TenantCoreApi.Infrastructure.Services;
using Xunit;

namespace TenantCoreApi.Tests.Middleware;

/// <summary>
/// Unit tests for JwtValidationMiddleware.
/// Tests JWT validation, claim extraction, and tenant context setup.
/// </summary>
public class JwtValidationMiddlewareTests
{
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly Mock<ILogger<JwtValidationMiddleware>> _loggerMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<IJwksService> _jwksServiceMock;
    private readonly JwtValidationMiddleware _middleware;
    private readonly DefaultHttpContext _httpContext;

    public JwtValidationMiddlewareTests()
    {
        _nextMock = new Mock<RequestDelegate>();
        _loggerMock = new Mock<ILogger<JwtValidationMiddleware>>();
        _configurationMock = new Mock<IConfiguration>();
        _jwksServiceMock = new Mock<IJwksService>();
        
        // Setup default configuration
        _configurationMock.Setup(x => x["Ory:Kratos:AdminUrl"]).Returns("http://localhost:4434");
        
        // Setup JWKS service to return a mock key for testing
        // In real scenarios, this would fetch from Kratos
        // For testing, we'll return a symmetric key that matches our test token
        var testKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("test-secret-key-that-is-at-least-32-characters-long-for-testing"));
        _jwksServiceMock
            .Setup(x => x.ResolveSigningKeyAsync(
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<SecurityToken>(),
                It.IsAny<TokenValidationParameters>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(testKey); // Return a test key for signature validation
        
        _middleware = new JwtValidationMiddleware(
            _nextMock.Object, 
            _loggerMock.Object,
            _configurationMock.Object,
            _jwksServiceMock.Object);
        _httpContext = new DefaultHttpContext();
        _httpContext.Response.Body = new MemoryStream();
    }

    #region Public Endpoint Tests

    /// <summary>
    /// Test: Should skip validation for tenant onboarding endpoint.
    /// Expected: Next middleware is called without validation.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ForOnboardEndpoint_ShouldSkipValidation()
    {
        // Arrange
        _httpContext.Request.Path = "/api/v1/tenants/onboard";
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _nextMock.Verify(x => x(_httpContext), Times.Once);
        _httpContext.Items.Should().NotContainKey("TenantId");
    }

    /// <summary>
    /// Test: Should skip validation for Swagger endpoint.
    /// Expected: Next middleware is called without validation.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ForSwaggerEndpoint_ShouldSkipValidation()
    {
        // Arrange
        _httpContext.Request.Path = "/swagger/index.html";
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _nextMock.Verify(x => x(_httpContext), Times.Once);
    }

    #endregion

    #region Missing Token Tests

    /// <summary>
    /// Test: Should return 401 when Authorization header is missing.
    /// Expected: 401 Unauthorized response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenAuthorizationHeaderMissing_ShouldReturn401()
    {
        // Arrange
        _httpContext.Request.Path = "/api/v1/users";

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(x => x(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>
    /// Test: Should return 401 when Authorization header doesn't start with Bearer.
    /// Expected: 401 Unauthorized response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenInvalidAuthorizationHeader_ShouldReturn401()
    {
        // Arrange
        _httpContext.Request.Path = "/api/v1/users";
        _httpContext.Request.Headers["Authorization"] = "Invalid token";

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be(401);
    }

    #endregion

    #region Valid Token Tests

    /// <summary>
    /// Test: Should successfully extract claims from valid JWT.
    /// Expected: TenantId, UserId, and other claims are set in HttpContext.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WithValidJwt_ShouldExtractClaims()
    {
        // Arrange
        var tenantId = Guid.NewGuid().ToString();
        var userId = "user-123";
        var userEmail = "user@test.com";
        var teams = "team1,team2";

        var token = CreateTestJwt(new Dictionary<string, string>
        {
            { "traits.tenant_id", tenantId },
            { "sub", userId },
            { "traits.email", userEmail },
            { "traits.teams", teams }
        });

        _httpContext.Request.Path = "/api/v1/users";
        _httpContext.Request.Headers["Authorization"] = $"Bearer {token}";
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        // Check if validation passed (status code should not be 401)
        if (_httpContext.Response.StatusCode == 401)
        {
            // Read the response body to see the error message
            _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
            var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
            throw new InvalidOperationException($"JWT validation failed with status 401. Response: {responseBody}");
        }
        
        _httpContext.Items["TenantId"].Should().Be(tenantId);
        _httpContext.Items["UserId"].Should().Be(userId);
        _httpContext.Items["UserEmail"].Should().Be(userEmail);
        _httpContext.Items["Teams"].Should().Be(teams);
        _nextMock.Verify(x => x(_httpContext), Times.Once);
    }

    /// <summary>
    /// Test: Should return 401 when required claims are missing.
    /// Expected: 401 Unauthorized response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenRequiredClaimsMissing_ShouldReturn401()
    {
        // Arrange
        var token = CreateTestJwt(new Dictionary<string, string>
        {
            { "email", "user@test.com" } // Missing tenant_id and sub
        });

        _httpContext.Request.Path = "/api/v1/users";
        _httpContext.Request.Headers["Authorization"] = $"Bearer {token}";

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(x => x(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle invalid JWT token gracefully.
    /// Expected: 401 Unauthorized response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WithInvalidJwt_ShouldReturn401()
    {
        // Arrange
        _httpContext.Request.Path = "/api/v1/users";
        _httpContext.Request.Headers["Authorization"] = "Bearer invalid.jwt.token";

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(x => x(It.IsAny<HttpContext>()), Times.Never);
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Creates a test JWT token with specified claims.
    /// The token is created with the correct issuer and expiration to pass validation.
    /// The token is signed with a test key that matches the mocked JWKS service response.
    /// </summary>
    private string CreateTestJwt(Dictionary<string, string> claims)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var issuer = "http://localhost:4434"; // Must match the configured Kratos URL (without trailing slash)
        
        // Create all claims
        var allClaims = new List<Claim>(claims.Select(c => new Claim(c.Key, c.Value)));
        
        // Create signed token with test key (matches the key returned by mocked JWKS service)
        var testKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("test-secret-key-that-is-at-least-32-characters-long-for-testing"));
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(allClaims),
            Issuer = issuer,
            Expires = DateTime.UtcNow.AddHours(1),
            NotBefore = DateTime.UtcNow.AddMinutes(-5),
            SigningCredentials = new SigningCredentials(testKey, SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    #endregion
}
