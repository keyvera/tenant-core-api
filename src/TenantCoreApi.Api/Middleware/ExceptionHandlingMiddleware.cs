using System.Net;
using System.Text.Json;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Constants;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace TenantCoreApi.Api.Middleware;

/// <summary>
/// Middleware to handle exceptions and return structured error responses.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next, 
        ILogger<ExceptionHandlingMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();
        
        var statusCode = exception switch
        {
            ArgumentException => HttpStatusCode.BadRequest,
            InvalidOperationException => HttpStatusCode.BadRequest,
            UnauthorizedAccessException => HttpStatusCode.Unauthorized,
            KeyNotFoundException => HttpStatusCode.NotFound,
            _ => HttpStatusCode.InternalServerError
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        // In production, sanitize error messages to prevent information disclosure
        // In development, include detailed error information for debugging
        var isDevelopment = _environment.IsDevelopment();
        
        string errorMessage;
        if (isDevelopment)
        {
            // In development, include full exception details
            errorMessage = exception.Message;
        }
        else
        {
            // In production, return generic messages based on exception type
            errorMessage = exception switch
            {
                ArgumentException => "Invalid request parameters.",
                InvalidOperationException => "The requested operation cannot be performed.",
                UnauthorizedAccessException => "Access denied.",
                KeyNotFoundException => "The requested resource was not found.",
                _ => "An error occurred while processing your request."
            };
        }

        // Map exception types to standard error codes
        var errorCode = exception switch
        {
            ArgumentException => ErrorCodes.ValidationError,
            InvalidOperationException => ErrorCodes.BadRequest,
            UnauthorizedAccessException => ErrorCodes.Unauthorized,
            KeyNotFoundException => ErrorCodes.NotFound,
            _ => ErrorCodes.InternalServerError
        };

        var errorResponse = new ErrorResponse
        {
            Error = errorCode,
            Message = errorMessage,
            CorrelationId = correlationId
        };

        // Log detailed error information server-side only
        _logger.LogError(exception, 
            "Exception occurred. CorrelationId: {CorrelationId}, ExceptionType: {ExceptionType}, Message: {Message}",
            correlationId, exception.GetType().Name, exception.Message);

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, jsonOptions));
    }
}
