using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using TenantCoreApi.Application.Interfaces;

namespace TenantCoreApi.Infrastructure.Services.Keto;

/// <summary>
/// Service implementation for ORY Keto integration.
/// </summary>
public class KetoService : IKetoService
{
    private readonly HttpClient _readClient;
    private readonly HttpClient _writeClient;
    private readonly ILogger<KetoService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public KetoService(
        IHttpClientFactory httpClientFactory,
        ILogger<KetoService> logger)
    {
        _readClient = httpClientFactory.CreateClient("KetoRead");
        _writeClient = httpClientFactory.CreateClient("KetoWrite");
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<bool> CheckPermissionAsync(
        string subject,
        string @namespace,
        string objectId,
        string relation,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Checking permission: {Subject} {Namespace}:{ObjectId}#{Relation}", subject, @namespace, objectId, relation);

        var request = new KetoRelationTupleRequest
        {
            Namespace = @namespace,
            Object = objectId,
            Relation = relation,
            SubjectId = subject
        };

        try
        {
            var response = await _readClient.PostAsJsonAsync("/relation-tuples/check", request, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("HTTP error checking permission: {Subject} {Namespace}:{ObjectId}#{Relation}. StatusCode: {StatusCode}, Response: {Response}", 
                    subject, @namespace, objectId, relation, statusCode, responseBody);
                response.EnsureSuccessStatusCode();
            }

            var result = await response.Content.ReadFromJsonAsync<KetoCheckResponse>(_jsonOptions, cancellationToken);
            var allowed = result?.Allowed ?? false;

            _logger.LogInformation("Permission check result: {Allowed} for {Subject} {Namespace}:{ObjectId}#{Relation}", allowed, subject, @namespace, objectId, relation);
            return allowed;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error checking permission: {Subject} {Namespace}:{ObjectId}#{Relation}. Message: {Message}", 
                subject, @namespace, objectId, relation, ex.Message);
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout checking permission: {Subject} {Namespace}:{ObjectId}#{Relation}", subject, @namespace, objectId, relation);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error checking permission: {Subject} {Namespace}:{ObjectId}#{Relation}", subject, @namespace, objectId, relation);
            throw;
        }
    }

    public async Task CreateRelationTupleAsync(
        string @namespace,
        string objectId,
        string relation,
        string subject,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);

        var request = new KetoRelationTupleRequest
        {
            Namespace = @namespace,
            Object = objectId,
            Relation = relation,
            SubjectId = subject
        };

        try
        {
            var response = await _writeClient.PutAsJsonAsync("/admin/relation-tuples", request, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("HTTP error creating relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}. StatusCode: {StatusCode}, Response: {Response}", 
                    @namespace, objectId, relation, subject, statusCode, responseBody);
                response.EnsureSuccessStatusCode();
            }

            _logger.LogInformation("Created relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error creating relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}. Message: {Message}", 
                @namespace, objectId, relation, subject, ex.Message);
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout creating relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);
            throw;
        }
    }

    public async Task DeleteRelationTupleAsync(
        string @namespace,
        string objectId,
        string relation,
        string subject,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);

        var request = new KetoRelationTupleRequest
        {
            Namespace = @namespace,
            Object = objectId,
            Relation = relation,
            SubjectId = subject
        };

        try
        {
            var response = await _writeClient.SendAsync(
                new HttpRequestMessage(HttpMethod.Delete, "/admin/relation-tuples")
                {
                    Content = JsonContent.Create(request)
                },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("HTTP error deleting relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}. StatusCode: {StatusCode}, Response: {Response}", 
                    @namespace, objectId, relation, subject, statusCode, responseBody);
                response.EnsureSuccessStatusCode();
            }

            _logger.LogInformation("Deleted relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error deleting relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}. Message: {Message}", 
                @namespace, objectId, relation, subject, ex.Message);
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout deleting relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error deleting relation tuple: {Namespace}:{ObjectId}#{Relation}@{Subject}", @namespace, objectId, relation, subject);
            throw;
        }
    }

    private class KetoCheckResponse
    {
        public bool Allowed { get; set; }
    }

    private class KetoRelationTupleRequest
    {
        [JsonPropertyName("namespace")]
        public string Namespace { get; set; } = string.Empty;

        [JsonPropertyName("object")]
        public string Object { get; set; } = string.Empty;

        [JsonPropertyName("relation")]
        public string Relation { get; set; } = string.Empty;

        [JsonPropertyName("subject_id")]
        public string? SubjectId { get; set; }
    }
}
