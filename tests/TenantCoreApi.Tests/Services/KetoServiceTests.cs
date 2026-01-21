using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;
using System.Text.Json;
using TenantCoreApi.Infrastructure.Services.Keto;
using Xunit;

namespace TenantCoreApi.Tests.Services;

/// <summary>
/// Unit tests for KetoService.
/// Tests Keto integration including permission checks and relation tuple management.
/// </summary>
public class KetoServiceTests
{
    private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;
    private readonly Mock<HttpMessageHandler> _readHandlerMock;
    private readonly Mock<HttpMessageHandler> _writeHandlerMock;
    private readonly HttpClient _readClient;
    private readonly HttpClient _writeClient;
    private readonly Mock<ILogger<KetoService>> _loggerMock;
    private readonly KetoService _service;

    public KetoServiceTests()
    {
        _readHandlerMock = new Mock<HttpMessageHandler>();
        _writeHandlerMock = new Mock<HttpMessageHandler>();
        _readClient = new HttpClient(_readHandlerMock.Object)
        {
            BaseAddress = new Uri("http://keto:4466")
        };
        _writeClient = new HttpClient(_writeHandlerMock.Object)
        {
            BaseAddress = new Uri("http://keto:4467")
        };

        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
        _httpClientFactoryMock.Setup(x => x.CreateClient("KetoRead")).Returns(_readClient);
        _httpClientFactoryMock.Setup(x => x.CreateClient("KetoWrite")).Returns(_writeClient);

        _loggerMock = new Mock<ILogger<KetoService>>();
        _service = new KetoService(_httpClientFactoryMock.Object, _loggerMock.Object);
    }

    #region CheckPermissionAsync Tests

    /// <summary>
    /// Test: Should return true when permission is granted.
    /// Expected: True is returned from Keto check.
    /// </summary>
    [Fact]
    public async Task CheckPermissionAsync_WhenPermissionGranted_ShouldReturnTrue()
    {
        // Arrange
        var subject = "user:123";
        var @namespace = "tenants";
        var objectId = "tenant-123";
        var relation = "admin";

        var ketoResponse = new { allowed = true };
        var responseContent = JsonSerializer.Serialize(ketoResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _readHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri!.ToString().Contains("/relation-tuples/check")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.CheckPermissionAsync(subject, @namespace, objectId, relation, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when permission is denied.
    /// Expected: False is returned from Keto check.
    /// </summary>
    [Fact]
    public async Task CheckPermissionAsync_WhenPermissionDenied_ShouldReturnFalse()
    {
        // Arrange
        var subject = "user:123";
        var @namespace = "tenants";
        var objectId = "tenant-123";
        var relation = "admin";

        var ketoResponse = new { allowed = false };
        var responseContent = JsonSerializer.Serialize(ketoResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
        };

        _readHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _service.CheckPermissionAsync(subject, @namespace, objectId, relation, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task CheckPermissionAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _readHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        // HttpClient throws TaskCanceledException when cancelled, which inherits from OperationCanceledException
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => 
            _service.CheckPermissionAsync("user:123", "tenants", "tenant-123", "admin", cancellationTokenSource.Token));
    }

    #endregion

    #region CreateRelationTupleAsync Tests

    /// <summary>
    /// Test: Should successfully create a relation tuple.
    /// Expected: Create request is sent to Keto write endpoint successfully.
    /// </summary>
    [Fact]
    public async Task CreateRelationTupleAsync_WithValidRequest_ShouldCreateSuccessfully()
    {
        // Arrange
        var @namespace = "tenants";
        var objectId = "tenant-123";
        var relation = "admin";
        var subject = "user:123";

        var httpResponse = new HttpResponseMessage(HttpStatusCode.Created);

        _writeHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Put &&
                    req.RequestUri!.ToString().Contains("/admin/relation-tuples")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        await _service.CreateRelationTupleAsync(@namespace, objectId, relation, subject, CancellationToken.None);

        // Assert - No exception thrown means success
        _writeHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put),
            ItExpr.IsAny<CancellationToken>());
    }

    #endregion

    #region DeleteRelationTupleAsync Tests

    /// <summary>
    /// Test: Should successfully delete a relation tuple.
    /// Expected: Delete request is sent to Keto write endpoint successfully.
    /// </summary>
    [Fact]
    public async Task DeleteRelationTupleAsync_WithValidRequest_ShouldDeleteSuccessfully()
    {
        // Arrange
        var @namespace = "tenants";
        var objectId = "tenant-123";
        var relation = "admin";
        var subject = "user:123";

        var httpResponse = new HttpResponseMessage(HttpStatusCode.NoContent);

        _writeHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Delete &&
                    req.RequestUri!.ToString().Contains("/admin/relation-tuples")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        await _service.DeleteRelationTupleAsync(@namespace, objectId, relation, subject, CancellationToken.None);

        // Assert - No exception thrown means success
        _writeHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete),
            ItExpr.IsAny<CancellationToken>());
    }

    #endregion
}
