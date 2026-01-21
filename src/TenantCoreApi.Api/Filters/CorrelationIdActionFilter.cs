using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Api.Filters;

/// <summary>
/// Action filter to ensure correlation IDs are included in all error responses.
/// </summary>
public class CorrelationIdActionFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        // No action needed before execution
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        // Ensure correlation ID is in ErrorResponse if present
        if (context.Result is ObjectResult objectResult && objectResult.Value is ErrorResponse errorResponse)
        {
            var correlationId = context.HttpContext.Items["CorrelationId"]?.ToString();
            if (!string.IsNullOrEmpty(correlationId) && string.IsNullOrEmpty(errorResponse.CorrelationId))
            {
                errorResponse.CorrelationId = correlationId;
            }
        }
    }
}
