using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TenantCoreApi.Application.Interfaces;

namespace TenantCoreApi.Infrastructure.Services.Hydra;

/// <summary>
/// Service implementation for ORY Hydra integration.
/// </summary>
public class HydraService : IHydraService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HydraService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public HydraService(HttpClient httpClient, ILogger<HydraService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<TokenIntrospectionResult?> IntrospectTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Introspecting token");

        var request = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("token", token)
        });

        var response = await _httpClient.PostAsync("/oauth2/introspect", request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<TokenIntrospectionResult>(_jsonOptions, cancellationToken);
        return result;
    }

    public async Task<bool> ValidateJwtAsync(string token, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Validating JWT token");

        try
        {
            var result = await IntrospectTokenAsync(token, cancellationToken);
            return result?.Active ?? false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating JWT token");
            return false;
        }
    }
}
