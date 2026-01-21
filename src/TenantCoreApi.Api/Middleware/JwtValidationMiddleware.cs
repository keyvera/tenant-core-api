using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TenantCoreApi.Infrastructure.Services;

namespace TenantCoreApi.Api.Middleware;

/// <summary>
/// Middleware to validate JWT tokens and extract claims.
/// This middleware validates JWT signature, expiration, and extracts tenant_id and user information.
/// </summary>
public class JwtValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<JwtValidationMiddleware> _logger;
    private readonly IConfiguration _configuration;
    private readonly IJwksService _jwksService;
    private readonly string _kratosUrl;
    private readonly string _issuer;

    public JwtValidationMiddleware(
        RequestDelegate next, 
        ILogger<JwtValidationMiddleware> logger,
        IConfiguration configuration,
        IJwksService jwksService)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
        _jwksService = jwksService;
        _kratosUrl = _configuration["Ory:Kratos:AdminUrl"] ?? "http://localhost:4434";
        _issuer = _kratosUrl.TrimEnd('/');
    }

    private TokenValidationParameters CreateTokenValidationParameters()
    {
        return new TokenValidationParameters
        {
            // Validate issuer (Kratos)
            ValidateIssuer = true,
            ValidIssuer = _issuer,
            
            // Validate audience (optional, can be configured)
            ValidateAudience = false, // Kratos tokens may not have audience
            
            // Validate expiration
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(5), // Allow 5 minutes clock skew
            
            // Validate signature using JWKS from Kratos
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            
            // Resolve signing key from JWKS based on token's kid (key ID)
            // Note: IssuerSigningKeyResolver is synchronous, so we use sync-over-async pattern
            IssuerSigningKeyResolver = (token, securityToken, kid, parameters) =>
            {
                try
                {
                    // Use sync-over-async pattern with ConfigureAwait(false) to avoid deadlocks
                    var signingKey = _jwksService.ResolveSigningKeyAsync(
                        _kratosUrl,
                        kid,
                        securityToken,
                        parameters,
                        CancellationToken.None)
                        .ConfigureAwait(false)
                        .GetAwaiter()
                        .GetResult();
                    
                    if (signingKey != null)
                    {
                        return new List<SecurityKey> { signingKey };
                    }
                    
                    _logger.LogWarning("Could not resolve signing key for kid: {Kid}", kid);
                    return new List<SecurityKey>();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error resolving signing key for kid: {Kid}", kid);
                    return new List<SecurityKey>();
                }
            }
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip JWT validation for OPTIONS requests (CORS preflight)
        if (context.Request.Method == "OPTIONS")
        {
            await _next(context);
            return;
        }

        // Skip JWT validation for public endpoints
        if (context.Request.Path.StartsWithSegments("/api/v1/tenants/onboard") ||
            context.Request.Path.StartsWithSegments("/api/v1/tenants/validate") ||
            context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/health"))
        {
            await _next(context);
            return;
        }

        var token = ExtractTokenFromHeader(context);
        if (string.IsNullOrEmpty(token))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Unauthorized: Missing or invalid token");
            return;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler();
            
            // Create token validation parameters with JWKS-based signature validation
            var tokenValidationParameters = CreateTokenValidationParameters();
            
            // Validate token structure, expiration, issuer, and signature
            SecurityToken validatedToken;
            ClaimsPrincipal principal;
            JwtSecurityToken jsonToken;
            
            try
            {
                principal = handler.ValidateToken(token, tokenValidationParameters, out validatedToken);
                jsonToken = validatedToken as JwtSecurityToken ?? handler.ReadJwtToken(token);
            }
            catch (SecurityTokenExpiredException)
            {
                _logger.LogWarning("JWT token has expired");
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized: Token has expired");
                return;
            }
            catch (SecurityTokenInvalidSignatureException)
            {
                _logger.LogWarning("JWT token signature is invalid");
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized: Invalid token signature");
                return;
            }
            catch (SecurityTokenInvalidIssuerException ex)
            {
                _logger.LogWarning(ex, "JWT token issuer is invalid. Expected: {ExpectedIssuer}, Token issuer: {TokenIssuer}", 
                    _issuer, ex.InvalidIssuer);
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized: Invalid token issuer");
                return;
            }
            catch (SecurityTokenException ex)
            {
                _logger.LogWarning(ex, "JWT token validation failed: {ExceptionType}, Message: {Message}", 
                    ex.GetType().Name, ex.Message);
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized: Invalid token");
                return;
            }

            // Extract claims from validated token
            var tenantId = ExtractTenantId(jsonToken);
            var userId = ExtractUserId(jsonToken);
            var userEmail = ExtractUserEmail(jsonToken);
            var teams = ExtractTeams(jsonToken);

            if (string.IsNullOrEmpty(tenantId) || string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Missing required claims in JWT token");
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized: Missing required claims");
                return;
            }

            // Validate tenant_id is a valid GUID format
            if (!Guid.TryParse(tenantId, out var tenantGuid))
            {
                _logger.LogWarning("Invalid tenant_id format in JWT token: {TenantId}", tenantId);
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized: Invalid tenant_id format");
                return;
            }

            // Store validated tenantId in HttpContext for use by TenantContextService
            context.Items["TenantId"] = tenantId;
            context.Items["UserId"] = userId;
            context.Items["UserEmail"] = userEmail;
            context.Items["Teams"] = string.Join(",", teams);

            _logger.LogInformation("JWT validated for user {UserId} in tenant {TenantId}", userId, tenantId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating JWT token");
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Unauthorized: Invalid token");
            return;
        }

        await _next(context);
    }

    private string? ExtractTokenFromHeader(HttpContext context)
    {
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
        {
            return null;
        }

        return authHeader.Substring("Bearer ".Length).Trim();
    }

    private string? ExtractTenantId(JwtSecurityToken token)
    {
        // Try to get from traits.tenant_id claim
        var tenantIdClaim = token.Claims.FirstOrDefault(c => c.Type == "traits.tenant_id");
        if (tenantIdClaim != null)
        {
            return tenantIdClaim.Value;
        }

        // Fallback to tenant_id claim
        return token.Claims.FirstOrDefault(c => c.Type == "tenant_id")?.Value;
    }

    private string? ExtractUserId(JwtSecurityToken token)
    {
        return token.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == "identity_id")?.Value;
    }

    private string? ExtractUserEmail(JwtSecurityToken token)
    {
        // Try traits.email first
        var emailClaim = token.Claims.FirstOrDefault(c => c.Type == "traits.email");
        if (emailClaim != null)
        {
            return emailClaim.Value;
        }

        // Fallback to email claim
        return token.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
    }

    private List<string> ExtractTeams(JwtSecurityToken token)
    {
        // Try traits.teams first
        var teamsClaim = token.Claims.FirstOrDefault(c => c.Type == "traits.teams");
        if (teamsClaim != null && !string.IsNullOrEmpty(teamsClaim.Value))
        {
            return teamsClaim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        // Fallback to teams claim
        var teams = token.Claims.Where(c => c.Type == "teams").Select(c => c.Value).ToList();
        return teams;
    }
}
