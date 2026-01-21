using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for TenantRepository.
/// Tests repository operations using in-memory database including CRUD operations.
/// </summary>
public class TenantRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly TenantRepository _repository;

    private readonly MockTenantContext _mockTenantContext;

    public TenantRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new TenantRepository(_context, _mockTenantContext);
    }

    #region GetByIdAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve tenant by ID.
    /// Expected: Tenant is returned when found.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithValidId_ShouldReturnTenant()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId, // For Tenant entity, Id should equal TenantId
            TenantId = tenantId,
            Name = "Test Tenant",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(tenant.Id, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(tenant.Id);
        result.Name.Should().Be(tenant.Name);
    }

    /// <summary>
    /// Test: Should return null when tenant is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenTenantNotFound_ShouldReturnNull()
    {
        // Arrange
        var tenantId = Guid.NewGuid();

        // Act
        var result = await _repository.GetByIdAsync(tenantId, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a tenant.
    /// Expected: Tenant is saved to database and returned.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidTenant_ShouldCreateTenant()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "New Tenant",
            Description = "Test Description",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(tenant, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(tenant.Id);

        var savedTenant = await _context.Tenants.FindAsync(tenant.Id);
        savedTenant.Should().NotBeNull();
        savedTenant!.Name.Should().Be(tenant.Name);
    }

    #endregion

    #region UpdateAsync Tests

    /// <summary>
    /// Test: Should successfully update a tenant.
    /// Expected: Tenant is updated in database.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithValidTenant_ShouldUpdateTenant()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId, // For Tenant entity, Id should equal TenantId
            TenantId = tenantId,
            Name = "Original Tenant",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        tenant.Name = "Updated Tenant";
        tenant.UpdatedAt = DateTime.UtcNow;
        tenant.UpdatedBy = "admin";
        await _repository.UpdateAsync(tenant, CancellationToken.None);

        // Assert
        var updatedTenant = await _context.Tenants.FindAsync(tenant.Id);
        updatedTenant.Should().NotBeNull();
        updatedTenant!.Name.Should().Be("Updated Tenant");
        updatedTenant.UpdatedAt.Should().NotBeNull();
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when trying to update tenant from different tenant.
    /// Expected: Exception is thrown.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithDifferentTenant_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var tenantId1 = Guid.NewGuid();
        var tenantId2 = Guid.NewGuid();
        // First create the tenant with tenantId2 context
        _mockTenantContext.TenantId = tenantId2;
        var tenant = new Tenant
        {
            Id = tenantId2,
            TenantId = tenantId2,
            Name = "Other Tenant",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test cross-tenant update prevention
        _mockTenantContext.TenantId = tenantId1;

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repository.UpdateAsync(tenant, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should return null when trying to get tenant from different tenant.
    /// Expected: Null is returned (tenant isolation enforced).
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        var tenantId1 = Guid.NewGuid();
        var tenantId2 = Guid.NewGuid();
        // First create the tenant with tenantId2 context
        _mockTenantContext.TenantId = tenantId2;
        var tenant = new Tenant
        {
            Id = tenantId2,
            TenantId = tenantId2,
            Name = "Other Tenant",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test tenant isolation
        _mockTenantContext.TenantId = tenantId1;

        // Act
        var result = await _repository.GetByIdAsync(tenantId2, CancellationToken.None);

        // Assert
        result.Should().BeNull(); // Tenant isolation prevents access
    }

    #endregion

    #region ExistsAsync Tests

    /// <summary>
    /// Test: Should return true when tenant exists.
    /// Expected: True is returned.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenTenantExists_ShouldReturnTrue()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Test Tenant",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(tenant.Id, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when tenant does not exist.
    /// Expected: False is returned.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenTenantDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var tenantId = Guid.NewGuid();

        // Act
        var result = await _repository.ExistsAsync(tenantId, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should enforce tenant isolation - should return false when checking different tenant (defense in depth).
    /// Expected: False is returned when tenant context is set and checking different tenant.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenDifferentTenant_ShouldReturnFalse()
    {
        // Arrange
        var tenantId1 = Guid.NewGuid();
        var tenantId2 = Guid.NewGuid();
        
        // Create tenant2 with tenant2 context
        _mockTenantContext.TenantId = tenantId2;
        var tenant2 = new Tenant
        {
            Id = tenantId2,
            TenantId = tenantId2,
            Name = "Tenant 2",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant2);
        await _context.SaveChangesAsync();

        // Now set context to tenant1 and check for tenant2
        _mockTenantContext.TenantId = tenantId1;

        // Act
        var result = await _repository.ExistsAsync(tenantId2, CancellationToken.None);

        // Assert
        result.Should().BeFalse(); // Tenant isolation prevents checking other tenants
    }

    #endregion

    #region ExistsByNameAsync Tests

    /// <summary>
    /// Test: Should return true when tenant with name exists.
    /// Expected: True is returned.
    /// </summary>
    [Fact]
    public async Task ExistsByNameAsync_WhenTenantExists_ShouldReturnTrue()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Existing Tenant",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsByNameAsync("Existing Tenant", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when tenant with name does not exist.
    /// Expected: False is returned.
    /// </summary>
    [Fact]
    public async Task ExistsByNameAsync_WhenTenantDoesNotExist_ShouldReturnFalse()
    {
        // Act
        var result = await _repository.ExistsByNameAsync("Non-existent Tenant", CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when tenant with name is soft-deleted.
    /// Expected: False is returned (soft-deleted tenants are excluded).
    /// </summary>
    [Fact]
    public async Task ExistsByNameAsync_WhenTenantIsSoftDeleted_ShouldReturnFalse()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Deleted Tenant",
            IsActive = true,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsByNameAsync("Deleted Tenant", CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region ExistsByDomainAsync Tests

    /// <summary>
    /// Test: Should return true when tenant with domain exists.
    /// Expected: True is returned.
    /// </summary>
    [Fact]
    public async Task ExistsByDomainAsync_WhenTenantExists_ShouldReturnTrue()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Test Tenant",
            Domain = "example.com",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsByDomainAsync("example.com", CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when tenant with domain does not exist.
    /// Expected: False is returned.
    /// </summary>
    [Fact]
    public async Task ExistsByDomainAsync_WhenTenantDoesNotExist_ShouldReturnFalse()
    {
        // Act
        var result = await _repository.ExistsByDomainAsync("nonexistent.com", CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when domain is null or empty.
    /// Expected: False is returned.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExistsByDomainAsync_WhenDomainIsNullOrEmpty_ShouldReturnFalse(string? domain)
    {
        // Act
        var result = await _repository.ExistsByDomainAsync(domain!, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when tenant with domain is soft-deleted.
    /// Expected: False is returned (soft-deleted tenants are excluded).
    /// </summary>
    [Fact]
    public async Task ExistsByDomainAsync_WhenTenantIsSoftDeleted_ShouldReturnFalse()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        _mockTenantContext.TenantId = tenantId;
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Deleted Tenant",
            Domain = "deleted.com",
            IsActive = true,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsByDomainAsync("deleted.com", CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    public void Dispose()
    {
        _context.Dispose();
    }
}
