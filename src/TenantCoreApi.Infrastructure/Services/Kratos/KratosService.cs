using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using TenantCoreApi.Application.Interfaces;

namespace TenantCoreApi.Infrastructure.Services.Kratos;

/// <summary>
/// Service implementation for ORY Kratos integration.
/// </summary>
public class KratosService : IKratosService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<KratosService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public KratosService(HttpClient httpClient, ILogger<KratosService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };
    }

    public async Task<string> CreateIdentityAsync(CreateIdentityRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating Kratos identity for email {Email}", request.Email);

        var kratosRequest = new
        {
            schema_id = "default",
            traits = new
            {
                email = request.Email,
                name = new
                {
                    first = request.FirstName,
                    last = request.LastName
                },
                tenant_id = request.TenantId.ToString(),
                teams = request.Teams
            },
            credentials = new
            {
                password = new
                {
                    config = new
                    {
                        password = request.Password
                    }
                }
            }
        };

        var response = await _httpClient.PostAsJsonAsync("/admin/identities", kratosRequest, _jsonOptions, cancellationToken);
        response.EnsureSuccessStatusCode();

        var identity = await response.Content.ReadFromJsonAsync<KratosIdentityResponse>(_jsonOptions, cancellationToken);
        if (identity == null)
        {
            throw new InvalidOperationException("Failed to create Kratos identity");
        }

        _logger.LogInformation("Created Kratos identity {IdentityId}", identity.Id);
        return identity.Id;
    }

    public async Task UpdateIdentityTraitsAsync(string identityId, IdentityTraits traits, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating Kratos identity traits for {IdentityId}", identityId);

        var kratosRequest = new
        {
            traits = new
            {
                // email = traits.Email, Do not allow email to be updated
                name = new
                {
                    first = traits.FirstName,
                    last = traits.LastName
                },
                tenant_id = traits.TenantId.ToString(),
                teams = traits.Teams
            }
        };

        var response = await _httpClient.PutAsJsonAsync($"/admin/identities/{identityId}", kratosRequest, _jsonOptions, cancellationToken);
        response.EnsureSuccessStatusCode();

        _logger.LogInformation("Updated Kratos identity traits for {IdentityId}", identityId);
    }

    public async Task DeactivateIdentityAsync(string identityId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deactivating Kratos identity {IdentityId}", identityId);

        var response = await _httpClient.DeleteAsync($"/admin/identities/{identityId}", cancellationToken);
        response.EnsureSuccessStatusCode();

        _logger.LogInformation("Deactivated Kratos identity {IdentityId}", identityId);
    }

    public async Task<KratosIdentity?> GetIdentityAsync(string identityId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting Kratos identity {IdentityId}", identityId);

        var response = await _httpClient.GetAsync($"/admin/identities/{identityId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var identity = await response.Content.ReadFromJsonAsync<KratosIdentityResponse>(_jsonOptions, cancellationToken);
        if (identity == null)
        {
            return null;
        }

        return new KratosIdentity
        {
            Id = identity.Id,
            Active = identity.State == "active",
            Traits = new IdentityTraits
            {
                Email = identity.Traits?.Email ?? string.Empty,
                FirstName = identity.Traits?.Name?.First,
                LastName = identity.Traits?.Name?.Last,
                TenantId = Guid.TryParse(identity.Traits?.TenantId, out var tenantId) ? tenantId : Guid.Empty,
                Teams = identity.Traits?.Teams ?? new List<string>()
            }
        };
    }

    public async Task<IdentityCredentials> GetIdentityCredentialsAsync(string identityId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting credentials for Kratos identity {IdentityId}", identityId);

        var response = await _httpClient.GetAsync($"/admin/identities/{identityId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException($"Identity {identityId} not found");
        }

        response.EnsureSuccessStatusCode();

        var identity = await response.Content.ReadFromJsonAsync<KratosIdentityWithCredentialsResponse>(_jsonOptions, cancellationToken);
        if (identity == null)
        {
            throw new InvalidOperationException("Failed to get identity credentials");
        }

        var credentials = new IdentityCredentials
        {
            HasPassword = identity.Credentials?.ContainsKey("password") ?? false,
            HasTotp = identity.Credentials?.ContainsKey("totp") ?? false,
            HasWebAuthn = identity.Credentials?.ContainsKey("webauthn") ?? false,
        };

        // Count TOTP credentials
        // Kratos credentials structure: { "totp": { "ids": ["id1", "id2"], "config": {...} } }
        if (identity.Credentials?.TryGetValue("totp", out var totpCred) == true && totpCred != null)
        {
            try
            {
                var totpJson = System.Text.Json.JsonSerializer.Serialize(totpCred);
                var totpConfig = System.Text.Json.JsonSerializer.Deserialize<TotpCredentialConfig>(totpJson, _jsonOptions);
                credentials.TotpCount = totpConfig?.Ids?.Count ?? (totpConfig != null ? 1 : 0);
            }
            catch
            {
                // If parsing fails, assume at least one credential exists if the key is present
                credentials.TotpCount = 1;
            }
        }

        // Count WebAuthn credentials
        // Kratos credentials structure: { "webauthn": { "ids": ["id1", "id2"], "config": {...} } }
        if (identity.Credentials?.TryGetValue("webauthn", out var webauthnCred) == true && webauthnCred != null)
        {
            try
            {
                var webauthnJson = System.Text.Json.JsonSerializer.Serialize(webauthnCred);
                var webauthnConfig = System.Text.Json.JsonSerializer.Deserialize<WebAuthnCredentialConfig>(webauthnJson, _jsonOptions);
                credentials.WebAuthnCount = webauthnConfig?.Ids?.Count ?? (webauthnConfig != null ? 1 : 0);
            }
            catch
            {
                // If parsing fails, assume at least one credential exists if the key is present
                credentials.WebAuthnCount = 1;
            }
        }

        _logger.LogInformation("Retrieved credentials for identity {IdentityId}: Password={HasPassword}, TOTP={HasTotp}, WebAuthn={HasWebAuthn}", 
            identityId, credentials.HasPassword, credentials.HasTotp, credentials.HasWebAuthn);

        return credentials;
    }

    public async Task RemoveCredentialAsync(string identityId, string credentialType, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Removing {CredentialType} credential for Kratos identity {IdentityId}", credentialType, identityId);

        if (credentialType != "totp" && credentialType != "webauthn")
        {
            throw new ArgumentException($"Invalid credential type: {credentialType}. Only 'totp' and 'webauthn' are supported.", nameof(credentialType));
        }

        // Get current identity
        var response = await _httpClient.GetAsync($"/admin/identities/{identityId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException($"Identity {identityId} not found");
        }
        response.EnsureSuccessStatusCode();

        var identity = await response.Content.ReadFromJsonAsync<KratosIdentityWithCredentialsResponse>(_jsonOptions, cancellationToken);
        if (identity == null)
        {
            throw new InvalidOperationException("Failed to get identity");
        }

        // Prepare credentials for update - set the credential type to null to remove it
        // Kratos expects credentials as a dictionary where null values remove the credential
        var updatedCredentials = new Dictionary<string, object?>();
        if (identity.Credentials != null)
        {
            foreach (var cred in identity.Credentials)
            {
                if (cred.Key == credentialType)
                {
                    // Set to null to remove the credential
                    updatedCredentials[cred.Key] = null;
                }
                else
                {
                    // Keep other credentials as-is
                    updatedCredentials[cred.Key] = cred.Value;
                }
            }
        }
        else
        {
            // If no credentials exist, just set the one to remove as null
            updatedCredentials[credentialType] = null;
        }

        // Update identity without the credential
        // Use anonymous object with JsonSerializerOptions to handle null values properly
        var updateRequest = new
        {
            schema_id = identity.SchemaId ?? "default",
            traits = identity.Traits,
            credentials = updatedCredentials
        };

        var updateResponse = await _httpClient.PutAsJsonAsync($"/admin/identities/{identityId}", updateRequest, _jsonOptions, cancellationToken);
        updateResponse.EnsureSuccessStatusCode();

        _logger.LogInformation("Removed {CredentialType} credential for identity {IdentityId}", credentialType, identityId);
    }

    private class KratosIdentityResponse
    {
        public string Id { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public KratosTraits? Traits { get; set; }
    }

    private class KratosTraits
    {
        public string? Email { get; set; }
        public KratosName? Name { get; set; }
        public string? TenantId { get; set; }
        public List<string>? Teams { get; set; }
    }

    private class KratosName
    {
        public string? First { get; set; }
        public string? Last { get; set; }
    }

    private class KratosIdentityWithCredentialsResponse
    {
        public string Id { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string? SchemaId { get; set; }
        public KratosTraits? Traits { get; set; }
        public Dictionary<string, object>? Credentials { get; set; }
    }

    private class TotpCredentialConfig
    {
        public List<string>? Ids { get; set; }
    }

    private class WebAuthnCredentialConfig
    {
        public List<string>? Ids { get; set; }
    }
}
