using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace TenantCoreApi.Api.Middleware;

/// <summary>
/// Basic rate limiting middleware to prevent API abuse.
/// Note: For production, consider using AspNetCoreRateLimit package for more advanced features.
/// </summary>
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    
    // Rate limit configuration
    private const int MaxRequestsPerMinute = 100;
    private const int MaxRequestsPerHour = 1000;
    
    // In-memory rate limit tracking (for production, use distributed cache like Redis)
    private static readonly ConcurrentDictionary<string, RateLimitInfo> _rateLimitStore = new();
    
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(5);
    private DateTime _lastCleanup = DateTime.UtcNow;

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip rate limiting for OPTIONS requests (CORS preflight)
        if (context.Request.Method == "OPTIONS")
        {
            await _next(context);
            return;
        }

        // Skip rate limiting for public endpoints
        if (context.Request.Path.StartsWithSegments("/api/v1/tenants/onboard") ||
            context.Request.Path.StartsWithSegments("/api/v1/tenants/validate") ||
            context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/health"))
        {
            await _next(context);
            return;
        }

        // Get client identifier (IP address)
        var clientId = GetClientIdentifier(context);
        
        // Cleanup old entries periodically
        if (DateTime.UtcNow - _lastCleanup > _cleanupInterval)
        {
            CleanupOldEntries();
            _lastCleanup = DateTime.UtcNow;
        }

        // Check rate limits
        var rateLimitInfo = _rateLimitStore.GetOrAdd(clientId, _ => new RateLimitInfo());
        var now = DateTime.UtcNow;

        // Check per-minute limit
        rateLimitInfo.RequestsPerMinute.RemoveAll(r => r < now.AddMinutes(-1));
        if (rateLimitInfo.RequestsPerMinute.Count >= MaxRequestsPerMinute)
        {
            _logger.LogWarning("Rate limit exceeded for client {ClientId}: {Count} requests in the last minute", 
                clientId, rateLimitInfo.RequestsPerMinute.Count);
            context.Response.StatusCode = 429; // Too Many Requests
            context.Response.Headers.Append("Retry-After", "60"); // Retry after 60 seconds
            await context.Response.WriteAsync("Rate limit exceeded. Please try again later.");
            return;
        }

        // Check per-hour limit
        rateLimitInfo.RequestsPerHour.RemoveAll(r => r < now.AddHours(-1));
        if (rateLimitInfo.RequestsPerHour.Count >= MaxRequestsPerHour)
        {
            _logger.LogWarning("Rate limit exceeded for client {ClientId}: {Count} requests in the last hour", 
                clientId, rateLimitInfo.RequestsPerHour.Count);
            context.Response.StatusCode = 429; // Too Many Requests
            context.Response.Headers.Append("Retry-After", "3600"); // Retry after 1 hour
            await context.Response.WriteAsync("Rate limit exceeded. Please try again later.");
            return;
        }

        // Record the request
        rateLimitInfo.RequestsPerMinute.Add(now);
        rateLimitInfo.RequestsPerHour.Add(now);
        rateLimitInfo.LastRequestTime = now;

        await _next(context);
    }

    private string GetClientIdentifier(HttpContext context)
    {
        // Try to get IP from X-Forwarded-For header (for proxies/load balancers)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // X-Forwarded-For can contain multiple IPs, take the first one
            var firstIp = forwardedFor.Split(',')[0].Trim();
            return firstIp;
        }

        // Fallback to connection remote IP
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private void CleanupOldEntries()
    {
        var cutoffTime = DateTime.UtcNow.AddHours(-1);
        var keysToRemove = new List<string>();

        foreach (var kvp in _rateLimitStore)
        {
            var info = kvp.Value;
            if (info.LastRequestTime < cutoffTime)
            {
                keysToRemove.Add(kvp.Key);
            }
            else
            {
                // Cleanup old timestamps
                info.RequestsPerMinute.RemoveAll(r => r < cutoffTime);
                info.RequestsPerHour.RemoveAll(r => r < cutoffTime);
            }
        }

        foreach (var key in keysToRemove)
        {
            _rateLimitStore.TryRemove(key, out _);
        }
    }

    private class RateLimitInfo
    {
        public List<DateTime> RequestsPerMinute { get; set; } = new();
        public List<DateTime> RequestsPerHour { get; set; } = new();
        public DateTime LastRequestTime { get; set; } = DateTime.UtcNow;
    }
}
