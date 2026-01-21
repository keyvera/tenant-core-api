using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for UserRepository.
/// Tests repository operations using in-memory database including CRUD operations and tenant isolation.
/// </summary>
public class UserRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly UserRepository _repository;
    private readonly Guid _tenantId1;
    private readonly Guid _tenantId2;

    private readonly MockTenantContext _mockTenantContext;

    public UserRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new UserRepository(_context, _mockTenantContext);
        _tenantId1 = Guid.NewGuid();
        _tenantId2 = Guid.NewGuid();
    }

    #region GetByIdAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve user by ID within tenant.
    /// Expected: User is returned when found in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithValidIdAndTenant_ShouldReturnUser()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(user.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Email.Should().Be(user.Email);
    }

    /// <summary>
    /// Test: Should return null when user is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenUserNotFound_ShouldReturnNull()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var result = await _repository.GetByIdAsync(userId, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - user from different tenant should not be returned.
    /// Expected: Null is returned when user belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenUserInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2; // Set context to tenant 2
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Different tenant
            Email = "user@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(user.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull(); // Should not find user from different tenant
    }

    /// <summary>
    /// Test: Should not return soft-deleted users.
    /// Expected: Null is returned for soft-deleted user.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenUserIsDeleted_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "deleted@test.com",
            IsActive = false,
            IsDeleted = true, // Soft deleted
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(user.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull(); // Soft-deleted users should not be returned
    }

    #endregion

    #region GetByEmailAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve user by email within tenant.
    /// Expected: User is returned when found in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByEmailAsync_WithValidEmailAndTenant_ShouldReturnUser()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var email = "user@test.com";
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = email,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByEmailAsync(email, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(email);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - user with same email in different tenant should not be returned.
    /// Expected: Null is returned when email exists in different tenant.
    /// </summary>
    [Fact]
    public async Task GetByEmailAsync_WhenEmailInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2; // Set context to tenant 2
        var email = "user@test.com";
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Different tenant
            Email = email,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByEmailAsync(email, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull(); // Should not find user from different tenant
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a user.
    /// Expected: User is saved to database and returned.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidUser_ShouldCreateUser()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "newuser@test.com",
            FirstName = "New",
            LastName = "User",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(user, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(user.Id);

        var savedUser = await _context.Users.FindAsync(user.Id);
        savedUser.Should().NotBeNull();
        savedUser!.Email.Should().Be(user.Email);
    }

    #endregion

    #region UpdateAsync Tests

    /// <summary>
    /// Test: Should successfully update a user.
    /// Expected: User is updated in database.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithValidUser_ShouldUpdateUser()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "Original",
            LastName = "Name",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        user.FirstName = "Updated";
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = "admin";
        await _repository.UpdateAsync(user, CancellationToken.None);

        // Assert
        var updatedUser = await _context.Users.FindAsync(user.Id);
        updatedUser.Should().NotBeNull();
        updatedUser!.FirstName.Should().Be("Updated");
        updatedUser.UpdatedAt.Should().NotBeNull();
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when trying to update user from different tenant.
    /// Expected: Exception is thrown (security fix for cross-tenant data modification).
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithDifferentTenant_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        // First create the user with tenantId2 context
        _mockTenantContext.TenantId = _tenantId2;
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // User belongs to tenant2
            Email = "user@test.com",
            FirstName = "Test",
            LastName = "User",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test cross-tenant update prevention
        _mockTenantContext.TenantId = _tenantId1;

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repository.UpdateAsync(user, CancellationToken.None));
    }

    #endregion

    #region GetByTenantAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve users by tenant with pagination.
    /// Expected: Only users from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithValidTenant_ShouldReturnUsersFromTenant()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user1 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user1@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var user2 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user2@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.AddRange(user1, user2);
        await _context.SaveChangesAsync();

        _mockTenantContext.TenantId = _tenantId2;
        var user3 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Different tenant
            Email = "user3@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, 0, 100, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(u => u.TenantId == _tenantId1);
        result.Should().Contain(u => u.Id == user1.Id);
        result.Should().Contain(u => u.Id == user2.Id);
        result.Should().NotContain(u => u.Id == user3.Id);
    }

    /// <summary>
    /// Test: Should respect pagination parameters.
    /// Expected: Only requested number of users are returned.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithPagination_ShouldReturnPagedResults()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        for (int i = 0; i < 5; i++)
        {
            _context.Users.Add(new User
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId1,
                Email = $"user{i}@test.com",
                IsActive = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "system"
            });
        }

        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, 0, 2, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
    }

    #endregion

    #region CountByTenantAsync Tests

    /// <summary>
    /// Test: Should return correct count of users for a tenant.
    /// Expected: Count matches the number of non-deleted users in the tenant.
    /// </summary>
    [Fact]
    public async Task CountByTenantAsync_WithUsers_ShouldReturnCorrectCount()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user1 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user1@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var user2 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user2@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var user3 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user3@test.com",
            IsActive = true,
            IsDeleted = true, // Deleted user should not be counted
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.AddRange(user1, user2, user3);
        await _context.SaveChangesAsync();

        // Act
        var count = await _repository.CountByTenantAsync(_tenantId1, CancellationToken.None);

        // Assert
        count.Should().Be(2); // Only non-deleted users
    }

    /// <summary>
    /// Test: Should return zero when tenant has no users.
    /// Expected: Zero is returned for tenant with no users.
    /// </summary>
    [Fact]
    public async Task CountByTenantAsync_WhenNoUsersExist_ShouldReturnZero()
    {
        // Act
        var count = await _repository.CountByTenantAsync(_tenantId1, CancellationToken.None);

        // Assert
        count.Should().Be(0);
    }

    /// <summary>
    /// Test: Should only count users from the specified tenant.
    /// Expected: Users from other tenants are not included in count.
    /// </summary>
    [Fact]
    public async Task CountByTenantAsync_ShouldOnlyCountUsersFromSpecifiedTenant()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user1 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Email = "user1@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user1);
        await _context.SaveChangesAsync();

        _mockTenantContext.TenantId = _tenantId2;
        var user2 = new User
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Email = "user2@test.com",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user2);
        await _context.SaveChangesAsync();

        // Act
        var count = await _repository.CountByTenantAsync(_tenantId1, CancellationToken.None);

        // Assert
        count.Should().Be(1); // Only user from tenant1
    }

    #endregion

    public void Dispose()
    {
        _context.Dispose();
    }
}

/// <summary>
/// Mock tenant context for repository tests.
/// Allows setting tenant ID for testing.
/// </summary>
internal class MockTenantContext : TenantCoreApi.Application.Interfaces.ITenantContext
{
    public Guid TenantId { get; set; } = Guid.Empty;
    public string UserId { get; set; } = "system";
    public string UserEmail { get; set; } = "system@test.com";
    public List<string> Teams { get; set; } = new List<string>();
    public bool IsAuthenticated { get; set; } = false;
}
