using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace TenantCoreApi.Infrastructure.Services;

/// <summary>
/// Service for fetching and caching JWKS (JSON Web Key Set) from Kratos.
/// </summary>
public class JwksService : IJwksService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<JwksService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private const string CacheKey = "KratosJWKS";
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromHours(1);

    public JwksService(
        HttpClient httpClient,
        IMemoryCache cache,
        ILogger<JwksService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    /// <summary>
    /// Fetches JWKS from Kratos and caches it.
    /// </summary>
    public async Task<JsonWebKeySet> GetJwksAsync(string kratosUrl, CancellationToken cancellationToken = default)
    {
        // Try to get from cache first
        if (_cache.TryGetValue<JsonWebKeySet>(CacheKey, out var cachedJwks))
        {
            _logger.LogDebug("Returning JWKS from cache");
            return cachedJwks;
        }

        try
        {
            // Fetch JWKS from Kratos
            var jwksUrl = $"{kratosUrl.TrimEnd('/')}/.well-known/jwks.json";
            _logger.LogInformation("Fetching JWKS from {JwksUrl}", jwksUrl);

            var response = await _httpClient.GetAsync(jwksUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            var jwksJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var jwks = new JsonWebKeySet(jwksJson);

            // Cache the JWKS
            _cache.Set(CacheKey, jwks, CacheExpiration);
            _logger.LogInformation("Fetched and cached JWKS from Kratos. Found {KeyCount} keys", jwks.Keys.Count);

            return jwks;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to fetch JWKS from Kratos at {JwksUrl}", $"{kratosUrl}/.well-known/jwks.json");
            throw new InvalidOperationException("Failed to fetch JWKS from Kratos. JWT signature validation cannot be performed.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching JWKS from Kratos");
            throw;
        }
    }

    /// <summary>
    /// Resolves a signing key from JWKS based on the key ID (kid) from the token header.
    /// </summary>
    public async Task<SecurityKey?> ResolveSigningKeyAsync(
        string kratosUrl,
        string? kid,
        SecurityToken token,
        TokenValidationParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var jwks = await GetJwksAsync(kratosUrl, cancellationToken);
        
        // If kid is provided, try to find the specific key
        if (!string.IsNullOrEmpty(kid))
        {
            var key = jwks.GetSigningKeys().FirstOrDefault(k => k.KeyId == kid);
            if (key != null)
            {
                _logger.LogDebug("Resolved signing key for key ID {Kid}", kid);
                return key;
            }
            
            _logger.LogWarning("No signing key found for key ID {Kid} in JWKS", kid);
        }
        else
        {
            _logger.LogDebug("Token does not contain a key ID (kid), trying all available keys");
        }

        // If kid is not provided or not found, try the first available signing key
        // This is a fallback for tokens without kid (though not recommended in production)
        var fallbackKey = jwks.GetSigningKeys().FirstOrDefault();
        if (fallbackKey != null)
        {
            _logger.LogDebug("Using fallback signing key (no kid specified or kid not found)");
            return fallbackKey;
        }

        _logger.LogWarning("No signing keys available in JWKS");
        return null;
    }
}
