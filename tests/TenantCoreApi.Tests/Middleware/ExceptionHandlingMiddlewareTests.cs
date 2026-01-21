using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using System.Text;
using System.Text.Json;
using TenantCoreApi.Api.Middleware;
using TenantCoreApi.Application.Constants;
using Xunit;

namespace TenantCoreApi.Tests.Middleware;

/// <summary>
/// Unit tests for ExceptionHandlingMiddleware.
/// Tests exception handling including different exception types and status codes.
/// </summary>
public class ExceptionHandlingMiddlewareTests
{
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly Mock<ILogger<ExceptionHandlingMiddleware>> _loggerMock;
    private readonly Mock<IWebHostEnvironment> _environmentMock;
    private readonly ExceptionHandlingMiddleware _middleware;
    private readonly DefaultHttpContext _httpContext;

    public ExceptionHandlingMiddlewareTests()
    {
        _nextMock = new Mock<RequestDelegate>();
        _loggerMock = new Mock<ILogger<ExceptionHandlingMiddleware>>();
        _environmentMock = new Mock<IWebHostEnvironment>();
        
        // Default to production environment
        _environmentMock.Setup(x => x.EnvironmentName).Returns(Environments.Production);
        
        _middleware = new ExceptionHandlingMiddleware(
            _nextMock.Object, 
            _loggerMock.Object,
            _environmentMock.Object);
        _httpContext = new DefaultHttpContext();
        _httpContext.Response.Body = new MemoryStream();
    }

    #region Exception Handling Tests

    /// <summary>
    /// Test: Should handle ArgumentException and return 400 BadRequest.
    /// Expected: 400 status code with error response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenArgumentExceptionThrown_ShouldReturn400BadRequest()
    {
        // Arrange
        var exception = new ArgumentException("Invalid argument");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
        _httpContext.Response.ContentType.Should().Contain("application/json");
    }

    /// <summary>
    /// Test: Should handle InvalidOperationException and return 400 BadRequest.
    /// Expected: 400 status code with error response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenInvalidOperationExceptionThrown_ShouldReturn400BadRequest()
    {
        // Arrange
        var exception = new InvalidOperationException("Invalid operation");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Test: Should handle UnauthorizedAccessException and return 401 Unauthorized.
    /// Expected: 401 status code with error response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenUnauthorizedAccessExceptionThrown_ShouldReturn401Unauthorized()
    {
        // Arrange
        var exception = new UnauthorizedAccessException("Unauthorized");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Test: Should handle KeyNotFoundException and return 404 NotFound.
    /// Expected: 404 status code with error response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenKeyNotFoundExceptionThrown_ShouldReturn404NotFound()
    {
        // Arrange
        var exception = new KeyNotFoundException("Not found");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Test: Should handle generic Exception and return 500 InternalServerError.
    /// Expected: 500 status code with error response.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenGenericExceptionThrown_ShouldReturn500InternalServerError()
    {
        // Arrange
        var exception = new Exception("Internal error");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
    }

    /// <summary>
    /// Test: Should include correlation ID in error response.
    /// Expected: Error response contains correlation ID.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenExceptionThrown_ShouldIncludeCorrelationId()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();
        _httpContext.Items["CorrelationId"] = correlationId;
        var exception = new Exception("Test error");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain(correlationId);
    }

    /// <summary>
    /// Test: Should proceed normally when no exception is thrown.
    /// Expected: Next middleware is called.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenNoException_ShouldCallNextMiddleware()
    {
        // Arrange
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).Returns(Task.CompletedTask);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _nextMock.Verify(x => x(_httpContext), Times.Once);
    }

    /// <summary>
    /// Test: Should return detailed error message in development environment.
    /// Expected: Error response contains actual exception message.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenInDevelopment_ShouldReturnDetailedErrorMessage()
    {
        // Arrange
        _environmentMock.Setup(x => x.EnvironmentName).Returns(Environments.Development);
        var middleware = new ExceptionHandlingMiddleware(
            _nextMock.Object, 
            _loggerMock.Object,
            _environmentMock.Object);
        
        var exception = new ArgumentException("Detailed error message");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain("Detailed error message");
    }

    /// <summary>
    /// Test: Should return sanitized error message in production environment.
    /// Expected: Error response contains generic message, not actual exception details.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenInProduction_ShouldReturnSanitizedErrorMessage()
    {
        // Arrange
        _environmentMock.Setup(x => x.EnvironmentName).Returns(Environments.Production);
        var middleware = new ExceptionHandlingMiddleware(
            _nextMock.Object, 
            _loggerMock.Object,
            _environmentMock.Object);
        
        var exception = new ArgumentException("Detailed error message with sensitive info");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain("Invalid request parameters");
        responseBody.Should().NotContain("Detailed error message with sensitive info");
    }

    /// <summary>
    /// Test: Should return appropriate generic message for different exception types in production.
    /// Expected: Generic messages match exception types.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenInProduction_ShouldReturnAppropriateGenericMessage()
    {
        // Arrange
        _environmentMock.Setup(x => x.EnvironmentName).Returns(Environments.Production);
        var middleware = new ExceptionHandlingMiddleware(
            _nextMock.Object, 
            _loggerMock.Object,
            _environmentMock.Object);
        
        var exception = new KeyNotFoundException("Resource not found");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain("The requested resource was not found");
        responseBody.Should().NotContain("Resource not found");
    }

    /// <summary>
    /// Test: Should use standard error codes in error response.
    /// Expected: Error response contains standard error code, not exception type name.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_WhenExceptionThrown_ShouldUseStandardErrorCodes()
    {
        // Arrange
        var exception = new ArgumentException("Invalid argument");
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
        var errorResponse = JsonSerializer.Deserialize<Application.DTOs.ErrorResponse>(
            responseBody, 
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        
        errorResponse.Should().NotBeNull();
        errorResponse!.Error.Should().Be(ErrorCodes.ValidationError);
    }

    /// <summary>
    /// Test: Should map different exception types to appropriate standard error codes.
    /// Expected: Each exception type maps to correct error code.
    /// </summary>
    [Theory]
    [InlineData(typeof(ArgumentException), ErrorCodes.ValidationError)]
    [InlineData(typeof(InvalidOperationException), ErrorCodes.BadRequest)]
    [InlineData(typeof(UnauthorizedAccessException), ErrorCodes.Unauthorized)]
    [InlineData(typeof(KeyNotFoundException), ErrorCodes.NotFound)]
    [InlineData(typeof(Exception), ErrorCodes.InternalServerError)]
    public async Task InvokeAsync_ShouldMapExceptionTypesToStandardErrorCodes(Type exceptionType, string expectedErrorCode)
    {
        // Arrange
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Test message")!;
        _nextMock.Setup(x => x(It.IsAny<HttpContext>())).ThrowsAsync(exception);

        // Act
        await _middleware.InvokeAsync(_httpContext);

        // Assert
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(_httpContext.Response.Body).ReadToEndAsync();
        var errorResponse = JsonSerializer.Deserialize<Application.DTOs.ErrorResponse>(
            responseBody, 
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        
        errorResponse.Should().NotBeNull();
        errorResponse!.Error.Should().Be(expectedErrorCode);
    }

    #endregion
}
