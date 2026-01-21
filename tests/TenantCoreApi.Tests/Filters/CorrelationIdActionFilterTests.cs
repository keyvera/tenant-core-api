using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using TenantCoreApi.Api.Filters;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Constants;
using Xunit;

namespace TenantCoreApi.Tests.Filters;

/// <summary>
/// Unit tests for CorrelationIdActionFilter.
/// Tests that correlation IDs are added to error responses.
/// </summary>
public class CorrelationIdActionFilterTests
{
    private readonly CorrelationIdActionFilter _filter;

    public CorrelationIdActionFilterTests()
    {
        _filter = new CorrelationIdActionFilter();
    }

    /// <summary>
    /// Test: Should add correlation ID to ErrorResponse when present in HttpContext.
    /// Expected: ErrorResponse.CorrelationId is set from HttpContext.Items.
    /// </summary>
    [Fact]
    public void OnActionExecuted_WithErrorResponse_ShouldAddCorrelationId()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();
        var httpContext = new DefaultHttpContext();
        httpContext.Items["CorrelationId"] = correlationId;

        var errorResponse = new ErrorResponse
        {
            Error = ErrorCodes.ValidationError,
            Message = "Test error",
            CorrelationId = null // Initially null
        };

        var actionContext = new ActionContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()
        };

        var actionExecutedContext = new ActionExecutedContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Mock<ControllerBase>().Object)
        {
            Result = new ObjectResult(errorResponse)
        };

        // Act
        _filter.OnActionExecuted(actionExecutedContext);

        // Assert
        errorResponse.CorrelationId.Should().Be(correlationId);
    }

    /// <summary>
    /// Test: Should not overwrite existing correlation ID in ErrorResponse.
    /// Expected: Existing CorrelationId is preserved.
    /// </summary>
    [Fact]
    public void OnActionExecuted_WithExistingCorrelationId_ShouldNotOverwrite()
    {
        // Arrange
        var existingCorrelationId = Guid.NewGuid().ToString();
        var httpContextCorrelationId = Guid.NewGuid().ToString();
        var httpContext = new DefaultHttpContext();
        httpContext.Items["CorrelationId"] = httpContextCorrelationId;

        var errorResponse = new ErrorResponse
        {
            Error = ErrorCodes.ValidationError,
            Message = "Test error",
            CorrelationId = existingCorrelationId // Already set
        };

        var actionContext = new ActionContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()
        };

        var actionExecutedContext = new ActionExecutedContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Mock<ControllerBase>().Object)
        {
            Result = new ObjectResult(errorResponse)
        };

        // Act
        _filter.OnActionExecuted(actionExecutedContext);

        // Assert
        errorResponse.CorrelationId.Should().Be(existingCorrelationId);
        errorResponse.CorrelationId.Should().NotBe(httpContextCorrelationId);
    }

    /// <summary>
    /// Test: Should not affect non-ErrorResponse results.
    /// Expected: Other result types are not modified.
    /// </summary>
    [Fact]
    public void OnActionExecuted_WithNonErrorResponse_ShouldNotModify()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();
        var httpContext = new DefaultHttpContext();
        httpContext.Items["CorrelationId"] = correlationId;

        var userDto = new UserDto
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com"
        };

        var actionContext = new ActionContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()
        };

        var actionExecutedContext = new ActionExecutedContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Mock<ControllerBase>().Object)
        {
            Result = new ObjectResult(userDto)
        };

        // Act
        _filter.OnActionExecuted(actionExecutedContext);

        // Assert
        // No exception should be thrown, and UserDto should remain unchanged
        actionExecutedContext.Result.Should().BeOfType<ObjectResult>();
    }

    /// <summary>
    /// Test: Should handle null correlation ID in HttpContext gracefully.
    /// Expected: ErrorResponse.CorrelationId remains null if HttpContext has no correlation ID.
    /// </summary>
    [Fact]
    public void OnActionExecuted_WithNoCorrelationIdInContext_ShouldNotSet()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        // No CorrelationId in Items

        var errorResponse = new ErrorResponse
        {
            Error = ErrorCodes.ValidationError,
            Message = "Test error",
            CorrelationId = null
        };

        var actionContext = new ActionContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()
        };

        var actionExecutedContext = new ActionExecutedContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Mock<ControllerBase>().Object)
        {
            Result = new ObjectResult(errorResponse)
        };

        // Act
        _filter.OnActionExecuted(actionExecutedContext);

        // Assert
        errorResponse.CorrelationId.Should().BeNull();
    }
}
