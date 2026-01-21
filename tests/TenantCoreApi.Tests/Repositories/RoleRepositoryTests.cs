using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for RoleRepository.
/// Tests repository operations using in-memory database including CRUD operations and tenant isolation.
/// </summary>
public class RoleRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly RoleRepository _repository;
    private readonly Guid _tenantId1;
    private readonly Guid _tenantId2;

    private readonly MockTenantContext _mockTenantContext;

    public RoleRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new RoleRepository(_context, _mockTenantContext);
        _tenantId1 = Guid.NewGuid();
        _tenantId2 = Guid.NewGuid();
    }

    #region GetByIdAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve role by ID within tenant.
    /// Expected: Role is returned when found in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithValidIdAndTenant_ShouldReturnRole()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Test Role",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(role.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(role.Id);
        result.Name.Should().Be(role.Name);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - role from different tenant should not be returned.
    /// Expected: Null is returned when role belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenRoleInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2; // Set context to tenant 2
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Different tenant
            Name = "Test Role",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(role.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull(); // Should not find role from different tenant
    }

    /// <summary>
    /// Test: Should not return soft-deleted roles.
    /// Expected: Null is returned for soft-deleted role.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenRoleIsDeleted_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Deleted Role",
            IsActive = false,
            IsDeleted = true, // Soft deleted
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(role.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull(); // Soft-deleted roles should not be returned
    }

    #endregion

    #region GetByNameAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve role by name within tenant.
    /// Expected: Role is returned when found in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WithValidNameAndTenant_ShouldReturnRole()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var roleName = "Test Role";
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = roleName,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByNameAsync(roleName, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be(roleName);
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a role.
    /// Expected: Role is saved to database and returned.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidRole_ShouldCreateRole()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "New Role",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(role, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(role.Id);

        var savedRole = await _context.Roles.FindAsync(role.Id);
        savedRole.Should().NotBeNull();
        savedRole!.Name.Should().Be(role.Name);
    }

    #endregion

    #region UpdateAsync Tests

    /// <summary>
    /// Test: Should successfully update an existing role.
    /// Expected: Role properties are updated in database.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithValidRole_ShouldUpdateRole()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Original Role",
            Description = "Original Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        // Act
        role.Name = "Updated Role";
        role.Description = "Updated Description";
        _mockTenantContext.UserId = "admin"; // Set user ID for audit field
        await _repository.UpdateAsync(role, CancellationToken.None);

        // Assert
        var updatedRole = await _context.Roles.FindAsync(role.Id);
        updatedRole.Should().NotBeNull();
        updatedRole!.Name.Should().Be("Updated Role");
        updatedRole.Description.Should().Be("Updated Description");
        updatedRole.UpdatedAt.Should().NotBeNull();
        updatedRole.UpdatedBy.Should().Be("admin");
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when trying to update role from different tenant.
    /// Expected: Exception is thrown (security fix for cross-tenant data modification).
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithDifferentTenant_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        // First create the role with tenantId2 context
        _mockTenantContext.TenantId = _tenantId2;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Role belongs to tenant2
            Name = "Test Role",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test cross-tenant update prevention
        _mockTenantContext.TenantId = _tenantId1;

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repository.UpdateAsync(role, CancellationToken.None));
    }

    #endregion

    #region GetByTenantAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve roles by tenant with pagination.
    /// Expected: Only roles from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithValidTenant_ShouldReturnRolesFromTenant()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var role1 = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Role1",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role2 = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Role2",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.AddRange(role1, role2);
        await _context.SaveChangesAsync();

        _mockTenantContext.TenantId = _tenantId2;
        var role3 = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Different tenant
            Name = "Role3",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Roles.Add(role3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, 0, 100, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(r => r.TenantId == _tenantId1);
        result.Should().Contain(r => r.Id == role1.Id);
        result.Should().Contain(r => r.Id == role2.Id);
        result.Should().NotContain(r => r.Id == role3.Id);
    }

    #endregion

    public void Dispose()
    {
        _context.Dispose();
    }
}
