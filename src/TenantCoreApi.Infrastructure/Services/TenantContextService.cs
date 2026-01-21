using TenantCoreApi.Application.Interfaces;
using Microsoft.AspNetCore.Http;
namespace TenantCoreApi.Infrastructure.Services;

/// <summary>
/// Implementation of ITenantContext that reads from HttpContext.
/// This is set by middleware.
/// </summary>
public class TenantContextService : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantContextService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid TenantId
    {
        get
        {
            var tenantId = _httpContextAccessor.HttpContext?.Items["TenantId"]?.ToString();
            if (string.IsNullOrEmpty(tenantId) || !Guid.TryParse(tenantId, out var id) || id == Guid.Empty)
            {
                throw new InvalidOperationException("TenantId is required but was not found or is invalid in request context. Ensure JWT validation middleware has run and token contains valid tenant_id claim.");
            }
            return id;
        }
    }

    public string UserId
    {
        get
        {
            var userId = _httpContextAccessor.HttpContext?.Items["UserId"]?.ToString();
            if (string.IsNullOrEmpty(userId))
            {
                throw new InvalidOperationException("UserId is required but was not found in request context. Ensure JWT validation middleware has run and token contains valid user identity claim.");
            }
            return userId;
        }
    }

    public string UserEmail
    {
        get => _httpContextAccessor.HttpContext?.Items["UserEmail"]?.ToString() ?? string.Empty;
    }

    public List<string> Teams
    {
        get
        {
            var teams = _httpContextAccessor.HttpContext?.Items["Teams"]?.ToString();
            if (string.IsNullOrEmpty(teams))
                return new List<string>();

            return teams.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        }
    }

    public bool IsAuthenticated
    {
        get => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
    }
}
