using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Tests.TestHelpers;

/// <summary>
/// Test data builder for creating test entities and DTOs.
/// Provides fluent API for building test objects with sensible defaults.
/// </summary>
public static class TestDataBuilder
{
    /// <summary>
    /// Creates a User entity with default test values.
    /// </summary>
    public static User CreateUser(
        Guid? id = null,
        Guid? tenantId = null,
        string? email = null,
        string? firstName = null,
        string? lastName = null,
        bool isActive = true,
        bool isDeleted = false)
    {
        return new User
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId ?? Guid.NewGuid(),
            Email = email ?? "test@example.com",
            FirstName = firstName ?? "Test",
            LastName = lastName ?? "User",
            IsActive = isActive,
            IsDeleted = isDeleted,
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
    }

    /// <summary>
    /// Creates a UserDto with default test values.
    /// </summary>
    public static UserDto CreateUserDto(
        Guid? id = null,
        string? email = null,
        string? firstName = null,
        string? lastName = null,
        bool isActive = true)
    {
        return new UserDto
        {
            Id = id ?? Guid.NewGuid(),
            Email = email ?? "test@example.com",
            FirstName = firstName ?? "Test",
            LastName = lastName ?? "User",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a Tenant entity with default test values.
    /// </summary>
    public static Tenant CreateTenant(
        Guid? id = null,
        Guid? tenantId = null,
        string? name = null,
        string? description = null,
        bool isActive = true)
    {
        return new Tenant
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId ?? Guid.NewGuid(),
            Name = name ?? "Test Tenant",
            Description = description ?? "Test Description",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
    }

    /// <summary>
    /// Creates a Role entity with default test values.
    /// </summary>
    public static Role CreateRole(
        Guid? id = null,
        Guid? tenantId = null,
        string? name = null,
        string? description = null,
        bool isSystemRole = false,
        bool isActive = true)
    {
        return new Role
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId ?? Guid.NewGuid(),
            Name = name ?? "Test Role",
            Description = description ?? "Test Description",
            IsSystemRole = isSystemRole,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
    }

    /// <summary>
    /// Creates a Team entity with default test values.
    /// </summary>
    public static Team CreateTeam(
        Guid? id = null,
        Guid? tenantId = null,
        string? name = null,
        string? description = null,
        bool isActive = true)
    {
        return new Team
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId ?? Guid.NewGuid(),
            Name = name ?? "Test Team",
            Description = description ?? "Test Description",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
    }

    /// <summary>
    /// Creates a Permission entity with default test values.
    /// </summary>
    public static Permission CreatePermission(
        Guid? id = null,
        Guid? tenantId = null,
        string? name = null,
        string? resource = null,
        string? action = null,
        string? description = null)
    {
        return new Permission
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId ?? Guid.NewGuid(),
            Name = name ?? "Test Permission",
            Resource = resource ?? "test-resource",
            Action = action ?? "test-action",
            Description = description ?? "Test Description",
            IsSystemPermission = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
    }

    /// <summary>
    /// Creates a CreateUserRequest with default test values.
    /// </summary>
    public static CreateUserRequest CreateCreateUserRequest(
        string? email = null,
        string? password = null,
        string? firstName = null,
        string? lastName = null)
    {
        return new CreateUserRequest
        {
            Email = email ?? "test@example.com",
            Password = password ?? "SecurePass123!",
            FirstName = firstName ?? "Test",
            LastName = lastName ?? "User"
        };
    }

    /// <summary>
    /// Creates an OnboardTenantRequest with default test values.
    /// </summary>
    public static OnboardTenantRequest CreateOnboardTenantRequest(
        string? name = null,
        string? adminEmail = null,
        string? adminPassword = null)
    {
        return new OnboardTenantRequest
        {
            Name = name ?? "Test Tenant",
            Description = "Test Description",
            Domain = "test.com",
            AdminEmail = adminEmail ?? "admin@test.com",
            AdminPassword = adminPassword ?? "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };
    }
}
