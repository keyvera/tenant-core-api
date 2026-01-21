using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for PermissionRepository.
/// Tests repository operations using in-memory database including CRUD operations and tenant isolation.
/// </summary>
public class PermissionRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly PermissionRepository _repository;
    private readonly Guid _tenantId1;
    private readonly Guid _tenantId2;

    private readonly MockTenantContext _mockTenantContext;

    public PermissionRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new PermissionRepository(_context, _mockTenantContext);
        _tenantId1 = Guid.NewGuid();
        _tenantId2 = Guid.NewGuid();
    }

    #region GetByIdAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve permission by ID within tenant.
    /// Expected: Permission is returned when found in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithValidIdAndTenant_ShouldReturnPermission()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Test Permission",
            Resource = "test-resource",
            Action = "test-action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(permission.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(permission.Id);
        result.Name.Should().Be(permission.Name);
        result.TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return null when permission is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenPermissionNotFound_ShouldReturnNull()
    {
        // Arrange
        var permissionId = Guid.NewGuid();

        // Act
        var result = await _repository.GetByIdAsync(permissionId, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - permission from different tenant should not be returned.
    /// Expected: Null is returned when permission belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenPermissionInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Permission Tenant 2",
            Resource = "test-resource",
            Action = "test-action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(permission.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should not return soft-deleted permissions.
    /// Expected: Null is returned when permission is soft-deleted.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenPermissionIsSoftDeleted_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Deleted Permission",
            Resource = "test-resource",
            Action = "test-action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(permission.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetByNameAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve permission by name within tenant.
    /// Expected: Permission is returned when found by name in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WithValidNameAndTenant_ShouldReturnPermission()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Unique Permission Name",
            Resource = "test-resource",
            Action = "test-action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByNameAsync("Unique Permission Name", _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Unique Permission Name");
        result.TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return null when permission name is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WhenPermissionNameNotFound_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByNameAsync("Non-existent Permission", _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - permission with same name from different tenant should not be returned.
    /// Expected: Null is returned when permission belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WhenPermissionInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Shared Permission Name",
            Resource = "test-resource",
            Action = "test-action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByNameAsync("Shared Permission Name", _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a new permission.
    /// Expected: Permission is created and returned with generated ID.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidPermission_ShouldCreatePermission()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "New Permission",
            Resource = "new-resource",
            Action = "new-action",
            Description = "New Permission Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(permission, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(permission.Id);
        result.Name.Should().Be(permission.Name);

        // Verify permission was saved to database
        var savedPermission = await _context.Permissions.FindAsync(permission.Id);
        savedPermission.Should().NotBeNull();
        savedPermission!.Name.Should().Be("New Permission");
    }

    #endregion

    #region GetByTenantAsync Tests

    /// <summary>
    /// Test: Should return all permissions for a tenant with pagination.
    /// Expected: Only permissions from specified tenant are returned, ordered by name.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithValidTenant_ShouldReturnPermissionsForTenant()
    {
        // Arrange
        var permission1 = new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Permission A", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };
        var permission2 = new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Permission B", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };
        var permission3 = new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Permission C", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };
        var permission4 = new Permission { Id = Guid.NewGuid(), TenantId = _tenantId2, Name = "Permission D", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };

        // Save permissions for tenant1
        _mockTenantContext.TenantId = _tenantId1;
        _context.Permissions.AddRange(permission1, permission2, permission3);
        await _context.SaveChangesAsync();

        // Save permission for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Permissions.Add(permission4);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 0, take: 100, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(3);
        result.Should().OnlyContain(p => p.TenantId == _tenantId1);
        result.Should().BeInAscendingOrder(p => p.Name);
    }

    /// <summary>
    /// Test: Should respect pagination parameters.
    /// Expected: Only requested number of permissions are returned with correct skip.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithPagination_ShouldRespectSkipAndTake()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permissions = new List<Permission>
        {
            new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Permission A", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" },
            new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Permission B", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" },
            new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Permission C", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" }
        };

        _context.Permissions.AddRange(permissions);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 1, take: 1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Permission B");
    }

    /// <summary>
    /// Test: Should not return soft-deleted permissions.
    /// Expected: Soft-deleted permissions are excluded from results.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_ShouldExcludeSoftDeletedPermissions()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permissions = new List<Permission>
        {
            new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Active Permission", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" },
            new Permission { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Deleted Permission", Resource = "resource", Action = "action", IsSystemPermission = false, IsDeleted = true, CreatedAt = DateTime.UtcNow, CreatedBy = "system" }
        };

        _context.Permissions.AddRange(permissions);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 0, take: 100, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Active Permission");
    }

    /// <summary>
    /// Test: Should return empty list when tenant has no permissions.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WhenNoPermissionsExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 0, take: 100, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    #region GetByIdsAsync Tests

    /// <summary>
    /// Test: Should return permissions by their IDs within tenant.
    /// Expected: Only permissions with matching IDs from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByIdsAsync_WithValidIds_ShouldReturnMatchingPermissions()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission1 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Permission 1",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var permission2 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Permission 2",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var permission3 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Permission 3",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.AddRange(permission1, permission2, permission3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdsAsync(new[] { permission1.Id, permission2.Id }, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Id == permission1.Id);
        result.Should().Contain(p => p.Id == permission2.Id);
        result.Should().NotContain(p => p.Id == permission3.Id);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - permissions from different tenant should not be returned.
    /// Expected: Only permissions from specified tenant are returned even if IDs match.
    /// </summary>
    [Fact]
    public async Task GetByIdsAsync_WhenPermissionsInDifferentTenant_ShouldReturnOnlyTenantPermissions()
    {
        // Arrange
        var permission1 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Permission Tenant 1",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var permission2 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Permission Tenant 2",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Save permission1 with tenant1 context
        _mockTenantContext.TenantId = _tenantId1;
        _context.Permissions.Add(permission1);
        await _context.SaveChangesAsync();

        // Save permission2 with tenant2 context
        _mockTenantContext.TenantId = _tenantId2;
        _context.Permissions.Add(permission2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdsAsync(new[] { permission1.Id, permission2.Id }, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().Id.Should().Be(permission1.Id);
        result.First().TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should not return soft-deleted permissions.
    /// Expected: Soft-deleted permissions are excluded from results.
    /// </summary>
    [Fact]
    public async Task GetByIdsAsync_ShouldExcludeSoftDeletedPermissions()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission1 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Active Permission",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var permission2 = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Deleted Permission",
            Resource = "resource",
            Action = "action",
            IsSystemPermission = false,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.AddRange(permission1, permission2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdsAsync(new[] { permission1.Id, permission2.Id }, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().Id.Should().Be(permission1.Id);
    }

    /// <summary>
    /// Test: Should return empty list when no matching permissions are found.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByIdsAsync_WhenNoMatchingPermissions_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByIdsAsync(new[] { Guid.NewGuid(), Guid.NewGuid() }, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    #region ExistsAsync Tests

    /// <summary>
    /// Test: Should return true when permission exists in tenant.
    /// Expected: True is returned for existing permission.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenPermissionExists_ShouldReturnTrue()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Existing Permission",
            Resource = "resource",
            Action = "action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(permission.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when permission does not exist.
    /// Expected: False is returned for non-existent permission.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenPermissionDoesNotExist_ShouldReturnFalse()
    {
        // Act
        var result = await _repository.ExistsAsync(Guid.NewGuid(), _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when permission exists in different tenant.
    /// Expected: False is returned due to tenant isolation.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenPermissionInDifferentTenant_ShouldReturnFalse()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Permission Tenant 2",
            Resource = "resource",
            Action = "action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(permission.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when permission is soft-deleted.
    /// Expected: False is returned for soft-deleted permission.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenPermissionIsSoftDeleted_ShouldReturnFalse()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Deleted Permission",
            Resource = "resource",
            Action = "action",
            Description = "Test Description",
            IsSystemPermission = false,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(permission.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}
