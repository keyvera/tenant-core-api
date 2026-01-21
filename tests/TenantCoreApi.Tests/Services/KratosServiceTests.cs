using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;
using System.Text.Json;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Infrastructure.Services.Kratos;
using Xunit;

namespace TenantCoreApi.Tests.Services;

/// <summary>
/// Unit tests for KratosService.
/// Tests Kratos integration including identity creation, updates, and deactivation.
/// </summary>
public class KratosServiceTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Mock<ILogger<KratosService>> _loggerMock;
    private readonly KratosService _service;

    public KratosServiceTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("http://kratos:4434")
        };
        _loggerMock = new Mock<ILogger<KratosService>>();
        _service = new KratosService(_httpClient, _loggerMock.Object);
    }

    #region CreateIdentityAsync Tests

    /// <summary>
    /// Test: Should successfully create a Kratos identity.
    /// Expected: Identity ID is returned from Kratos response.
    /// </summary>
    [Fact]
    public async Task CreateIdentityAsync_WithValidRequest_ShouldReturnIdentityId()
    {
        // Arrange
        var request = new CreateIdentityRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe",
            TenantId = Guid.NewGuid(),
            Teams = new List<string>()
        };

        var identityId = "kratos-identity-id-123";
        var kratosResponse = new
        {
            id = identityId,
            schema_id = "default",
            traits = new { },
            created_at = DateTime.UtcNow
        };

        var responseContent = JsonSerializer.Serialize(kratosResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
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
                    req.RequestUri!.ToString().Contains("/admin/identities")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.CreateIdentityAsync(request, CancellationToken.None);

        // Assert
        result.Should().Be(identityId);
    }

    /// <summary>
    /// Test: Should throw exception when Kratos returns error status.
    /// Expected: HttpRequestException is thrown.
    /// </summary>
    [Fact]
    public async Task CreateIdentityAsync_WhenKratosReturnsError_ShouldThrowException()
    {
        // Arrange
        var request = new CreateIdentityRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            TenantId = Guid.NewGuid()
        };

        var httpResponse = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("Bad Request", Encoding.UTF8, "text/plain")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => 
            _service.CreateIdentityAsync(request, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task CreateIdentityAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var request = new CreateIdentityRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            TenantId = Guid.NewGuid()
        };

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
            _service.CreateIdentityAsync(request, cancellationTokenSource.Token));
    }

    #endregion

    #region UpdateIdentityTraitsAsync Tests

    /// <summary>
    /// Test: Should successfully update identity traits.
    /// Expected: Update request is sent to Kratos successfully.
    /// </summary>
    [Fact]
    public async Task UpdateIdentityTraitsAsync_WithValidRequest_ShouldUpdateSuccessfully()
    {
        // Arrange
        var identityId = "kratos-identity-id";
        var traits = new IdentityTraits
        {
            Email = "updated@test.com",
            FirstName = "UpdatedFirstName",
            LastName = "UpdatedLastName",
            TenantId = Guid.NewGuid(),
            Teams = new List<string> { "team1" }
        };

        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Put &&
                    req.RequestUri!.ToString().Contains($"/admin/identities/{identityId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        await _service.UpdateIdentityTraitsAsync(identityId, traits, CancellationToken.None);

        // Assert - No exception thrown means success
        _httpMessageHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put),
            ItExpr.IsAny<CancellationToken>());
    }

    #endregion

    #region DeactivateIdentityAsync Tests

    /// <summary>
    /// Test: Should successfully deactivate an identity.
    /// Expected: Delete request is sent to Kratos successfully.
    /// </summary>
    [Fact]
    public async Task DeactivateIdentityAsync_WithValidIdentityId_ShouldDeactivateSuccessfully()
    {
        // Arrange
        var identityId = "kratos-identity-id";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.NoContent);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Delete &&
                    req.RequestUri!.ToString().Contains($"/admin/identities/{identityId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        await _service.DeactivateIdentityAsync(identityId, CancellationToken.None);

        // Assert - No exception thrown means success
        _httpMessageHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete),
            ItExpr.IsAny<CancellationToken>());
    }

    #endregion

    #region GetIdentityCredentialsAsync Tests

    /// <summary>
    /// Test: Should successfully get identity credentials.
    /// Expected: IdentityCredentials is returned with correct flags.
    /// </summary>
    [Fact]
    public async Task GetIdentityCredentialsAsync_WithValidIdentityId_ShouldReturnCredentials()
    {
        // Arrange
        var identityId = "kratos-identity-id";
        var kratosResponse = new
        {
            id = identityId,
            state = "active",
            schema_id = "default",
            traits = new
            {
                email = "user@test.com"
            },
            credentials = new Dictionary<string, object>
            {
                ["password"] = new { config = new { } },
                ["totp"] = new { ids = new[] { "totp-id-1" } },
                ["webauthn"] = new { ids = new[] { "webauthn-id-1", "webauthn-id-2" } }
            }
        };

        var responseContent = JsonSerializer.Serialize(kratosResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains($"/admin/identities/{identityId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.GetIdentityCredentialsAsync(identityId, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.HasPassword.Should().BeTrue();
        result.HasTotp.Should().BeTrue();
        result.HasWebAuthn.Should().BeTrue();
        result.TotpCount.Should().BeGreaterThan(0);
        result.WebAuthnCount.Should().BeGreaterThan(0);
    }

    /// <summary>
    /// Test: Should throw exception when identity not found.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task GetIdentityCredentialsAsync_WhenIdentityNotFound_ShouldThrowException()
    {
        // Arrange
        var identityId = "non-existent-id";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.NotFound);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _service.GetIdentityCredentialsAsync(identityId, CancellationToken.None));
    }

    #endregion

    #region RemoveCredentialAsync Tests

    /// <summary>
    /// Test: Should successfully remove TOTP credential.
    /// Expected: Credential is removed from identity.
    /// </summary>
    [Fact]
    public async Task RemoveCredentialAsync_WithTotpCredential_ShouldRemoveSuccessfully()
    {
        // Arrange
        var identityId = "kratos-identity-id";
        var credentialType = "totp";

        // First call - get identity
        var getIdentityResponse = new
        {
            id = identityId,
            state = "active",
            schema_id = "default",
            traits = new { email = "user@test.com" },
            credentials = new Dictionary<string, object>
            {
                ["password"] = new { config = new { } },
                ["totp"] = new { ids = new[] { "totp-id-1" } }
            }
        };

        var getResponseContent = JsonSerializer.Serialize(getIdentityResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var getHttpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(getResponseContent, Encoding.UTF8, "application/json")
        };

        // Second call - update identity
        var updateHttpResponse = new HttpResponseMessage(HttpStatusCode.OK);

        var callCount = 0;
        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() =>
            {
                callCount++;
                return callCount == 1 ? getHttpResponse : updateHttpResponse;
            });

        // Act
        await _service.RemoveCredentialAsync(identityId, credentialType, CancellationToken.None);

        // Assert - No exception thrown means success
        _httpMessageHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Exactly(2),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    /// <summary>
    /// Test: Should throw exception for invalid credential type.
    /// Expected: ArgumentException is thrown.
    /// </summary>
    [Fact]
    public async Task RemoveCredentialAsync_WithInvalidCredentialType_ShouldThrowException()
    {
        // Arrange
        var identityId = "kratos-identity-id";
        var credentialType = "invalid-type";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _service.RemoveCredentialAsync(identityId, credentialType, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should throw exception when identity not found.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task RemoveCredentialAsync_WhenIdentityNotFound_ShouldThrowException()
    {
        // Arrange
        var identityId = "non-existent-id";
        var credentialType = "totp";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.NotFound);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _service.RemoveCredentialAsync(identityId, credentialType, CancellationToken.None));
    }

    #endregion
}
