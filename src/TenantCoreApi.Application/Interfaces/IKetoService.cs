namespace TenantCoreApi.Application.Interfaces;

/// <summary>
/// Service interface for ORY Keto integration.
/// Handles authorization and permission checks.
/// </summary>
public interface IKetoService
{
    /// <summary>
    /// Checks if a subject has a specific permission on an object.
    /// </summary>
    Task<bool> CheckPermissionAsync(
        string subject,
        string @namespace,
        string objectId,
        string relation,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Creates a relation tuple in Keto.
    /// </summary>
    Task CreateRelationTupleAsync(
        string @namespace,
        string objectId,
        string relation,
        string subject,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Deletes a relation tuple from Keto.
    /// </summary>
    Task DeleteRelationTupleAsync(
        string @namespace,
        string objectId,
        string relation,
        string subject,
        CancellationToken cancellationToken = default);
}
