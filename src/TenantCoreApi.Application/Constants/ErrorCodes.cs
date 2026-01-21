namespace TenantCoreApi.Application.Constants;

/// <summary>
/// Standard error codes for consistent error responses across the API.
/// </summary>
public static class ErrorCodes
{
    /// <summary>
    /// Validation error - request validation failed.
    /// </summary>
    public const string ValidationError = "VALIDATION_ERROR";
    
    /// <summary>
    /// Not found error - requested resource was not found.
    /// </summary>
    public const string NotFound = "NOT_FOUND";
    
    /// <summary>
    /// Unauthorized error - authentication required or failed.
    /// </summary>
    public const string Unauthorized = "UNAUTHORIZED";
    
    /// <summary>
    /// Forbidden error - user lacks required permissions.
    /// </summary>
    public const string Forbidden = "FORBIDDEN";
    
    /// <summary>
    /// Conflict error - resource already exists or state conflict.
    /// </summary>
    public const string Conflict = "CONFLICT";
    
    /// <summary>
    /// Internal server error - unexpected server error.
    /// </summary>
    public const string InternalServerError = "INTERNAL_SERVER_ERROR";
    
    /// <summary>
    /// Bad request error - malformed request.
    /// </summary>
    public const string BadRequest = "BAD_REQUEST";
}
