using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.Helpers;
using TenantCoreApi.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case implementation for creating a user.
/// </summary>
public class CreateUserUseCase : ICreateUserUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IKratosService _kratosService;
    private readonly IKetoService _ketoService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateUserUseCase> _logger;

    public CreateUserUseCase(
        IUserRepository userRepository,
        IKratosService kratosService,
        IKetoService ketoService,
        ITenantContext tenantContext,
        ILogger<CreateUserUseCase> logger)
    {
        _userRepository = userRepository;
        _kratosService = kratosService;
        _ketoService = ketoService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<UserDto> ExecuteAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        // Check authorization
        var hasPermission = await _ketoService.CheckPermissionAsync(
            $"user:{_tenantContext.UserId}",
            "tenants",
            _tenantContext.TenantId.ToString(),
            "users:create",
            cancellationToken);

        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("User does not have permission to create users");
        }

        _logger.LogInformation("Creating user with email {Email} for tenant {TenantId}", request.Email, _tenantContext.TenantId);

        // Check if user already exists
        var existingUser = await _userRepository.GetByEmailAsync(request.Email, _tenantContext.TenantId, cancellationToken);
        if (existingUser != null)
        {
            throw new InvalidOperationException($"User with email {request.Email} already exists");
        }

        // Create Kratos identity
        var createIdentityRequest = new CreateIdentityRequest
        {
            Email = request.Email,
            Password = request.Password,
            FirstName = request.FirstName,
            LastName = request.LastName,
            TenantId = _tenantContext.TenantId,
            Teams = new List<string>()
        };

        var kratosIdentityId = await _kratosService.CreateIdentityAsync(createIdentityRequest, cancellationToken);
        _logger.LogInformation("Created Kratos identity {IdentityId}", kratosIdentityId);

        // Create user entity
        // Sanitize user-provided inputs to prevent XSS attacks
        // Note: Email is not sanitized as it's validated as email format
        // Audit fields (CreatedAt, CreatedBy, TenantId) will be set automatically by ApplicationDbContext.SaveChangesAsync
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            KratosIdentityId = kratosIdentityId,
            Email = request.Email, // Email is validated, no sanitization needed
            FirstName = InputSanitizer.Sanitize(request.FirstName),
            LastName = InputSanitizer.Sanitize(request.LastName),
            IsActive = true
        };

        await _userRepository.CreateAsync(user, cancellationToken);
        _logger.LogInformation("Created user {UserId}", user.Id);

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}
