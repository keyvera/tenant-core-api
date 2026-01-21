using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for RoleAssignmentRepository.
/// Tests repository operations using in-memory database including assignment operations and tenant isolation.
/// </summary>
public class RoleAssignmentRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly RoleAssignmentRepository _repository;
    private readonly Guid _tenantId1;
    private readonly Guid _tenantId2;
    private readonly Guid _userId1;
    private readonly Guid _userId2;
    private readonly Guid _teamId1;
    private readonly Guid _teamId2;
    private readonly Guid _roleId1;
    private readonly Guid _roleId2;

    private readonly MockTenantContext _mockTenantContext;

    public RoleAssignmentRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new RoleAssignmentRepository(_context, _mockTenantContext);
        _tenantId1 = Guid.NewGuid();
        _tenantId2 = Guid.NewGuid();
        _userId1 = Guid.NewGuid();
        _userId2 = Guid.NewGuid();
        _teamId1 = Guid.NewGuid();
        _teamId2 = Guid.NewGuid();
        _roleId1 = Guid.NewGuid();
        _roleId2 = Guid.NewGuid();
    }

    #region GetByIdAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve role assignment by ID within tenant.
    /// Expected: RoleAssignment is returned when found in correct tenant with navigation properties loaded.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithValidIdAndTenant_ShouldReturnRoleAssignment()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.Add(role);
        _context.RoleAssignments.Add(roleAssignment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(roleAssignment.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(roleAssignment.Id);
        result.RoleId.Should().Be(_roleId1);
        result.UserId.Should().Be(_userId1);
        result.TenantId.Should().Be(_tenantId1);
        result.Role.Should().NotBeNull();
        result.User.Should().NotBeNull();
    }

    /// <summary>
    /// Test: Should return null when role assignment is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenRoleAssignmentNotFound_ShouldReturnNull()
    {
        // Arrange
        var roleAssignmentId = Guid.NewGuid();

        // Act
        var result = await _repository.GetByIdAsync(roleAssignmentId, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - role assignment from different tenant should not be returned.
    /// Expected: Null is returned when role assignment belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenRoleAssignmentInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId2,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId2,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.Add(role);
        _context.RoleAssignments.Add(roleAssignment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(roleAssignment.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should not return soft-deleted role assignments.
    /// Expected: Null is returned when role assignment is soft-deleted.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenRoleAssignmentIsSoftDeleted_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.Add(role);
        _context.RoleAssignments.Add(roleAssignment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(roleAssignment.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a new user-scoped role assignment.
    /// Expected: RoleAssignment is created and returned with generated ID.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidUserRoleAssignment_ShouldCreateRoleAssignment()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(roleAssignment, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(roleAssignment.Id);
        result.RoleId.Should().Be(_roleId1);
        result.UserId.Should().Be(_userId1);

        // Verify role assignment was saved to database
        var savedRoleAssignment = await _context.RoleAssignments.FindAsync(roleAssignment.Id);
        savedRoleAssignment.Should().NotBeNull();
        savedRoleAssignment!.RoleId.Should().Be(_roleId1);
    }

    /// <summary>
    /// Test: Should successfully create a new team-scoped role assignment.
    /// Expected: RoleAssignment is created and returned with generated ID.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidTeamRoleAssignment_ShouldCreateRoleAssignment()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = _teamId1,
            TenantId = _tenantId1,
            Name = "Test Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = null,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(roleAssignment, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(roleAssignment.Id);
        result.RoleId.Should().Be(_roleId1);
        result.TeamId.Should().Be(_teamId1);

        // Verify role assignment was saved to database
        var savedRoleAssignment = await _context.RoleAssignments.FindAsync(roleAssignment.Id);
        savedRoleAssignment.Should().NotBeNull();
        savedRoleAssignment!.RoleId.Should().Be(_roleId1);
    }

    #endregion

    #region DeleteAsync Tests

    /// <summary>
    /// Test: Should successfully soft delete a role assignment.
    /// Expected: RoleAssignment is soft-deleted (IsDeleted = true) and UpdatedAt is set.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_WithValidRoleAssignment_ShouldSoftDeleteRoleAssignment()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.Add(role);
        _context.RoleAssignments.Add(roleAssignment);
        await _context.SaveChangesAsync();

        var beforeDelete = DateTime.UtcNow;

        // Act
        await _repository.DeleteAsync(roleAssignment, CancellationToken.None);

        // Assert
        var deletedRoleAssignment = await _context.RoleAssignments.FindAsync(roleAssignment.Id);
        deletedRoleAssignment.Should().NotBeNull();
        deletedRoleAssignment!.IsDeleted.Should().BeTrue();
        deletedRoleAssignment.UpdatedAt.Should().NotBeNull();
        deletedRoleAssignment.UpdatedAt.Should().BeAfter(beforeDelete);
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when trying to delete role assignment from different tenant.
    /// Expected: Exception is thrown (security fix for cross-tenant data deletion).
    /// </summary>
    [Fact]
    public async Task DeleteAsync_WithDifferentTenant_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        // First create the role assignment with tenantId2 context
        _mockTenantContext.TenantId = _tenantId2;
        var user = new User
        {
            Id = _userId2,
            TenantId = _tenantId2,
            Email = "user2@test.com",
            FirstName = "Jane",
            LastName = "Smith",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId2,
            TenantId = _tenantId2,
            Name = "Test Role 2",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Role assignment belongs to tenant2
            RoleId = _roleId2,
            UserId = _userId2,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.Add(role);
        _context.RoleAssignments.Add(roleAssignment);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test cross-tenant deletion prevention
        _mockTenantContext.TenantId = _tenantId1;

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repository.DeleteAsync(roleAssignment, CancellationToken.None));
    }

    #endregion

    #region GetByUserAsync Tests

    /// <summary>
    /// Test: Should return all role assignments for a user within tenant.
    /// Expected: All role assignments for the specified user are returned with Role navigation property loaded.
    /// </summary>
    [Fact]
    public async Task GetByUserAsync_WithValidUser_ShouldReturnRoleAssignments()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role1 = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Role 1",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role2 = new Role
        {
            Id = _roleId2,
            TenantId = _tenantId1,
            Name = "Role 2",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment1 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment2 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId2,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Roles.AddRange(role1, role2);
        _context.RoleAssignments.AddRange(roleAssignment1, roleAssignment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByUserAsync(_userId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().OnlyContain(ra => ra.UserId == _userId1 && ra.TenantId == _tenantId1);
        result.Should().OnlyContain(ra => ra.Role != null);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - role assignments from different tenant should not be returned.
    /// Expected: Only role assignments from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByUserAsync_WhenRoleAssignmentsInDifferentTenant_ShouldReturnOnlyTenantAssignments()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user1 = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user1@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var user2 = new User
        {
            Id = _userId2,
            TenantId = _tenantId2,
            Email = "user2@test.com",
            FirstName = "Jane",
            LastName = "Smith",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role1 = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Role Tenant 1",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role2 = new Role
        {
            Id = _roleId2,
            TenantId = _tenantId2,
            Name = "Role Tenant 2",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment1 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment2 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            RoleId = _roleId2,
            UserId = _userId2,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Save entities for tenant1 first
        _context.Users.Add(user1);
        _context.Roles.Add(role1);
        _context.RoleAssignments.Add(roleAssignment1);
        await _context.SaveChangesAsync();

        // Now save entities for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Users.Add(user2);
        _context.Roles.Add(role2);
        _context.RoleAssignments.Add(roleAssignment2);
        await _context.SaveChangesAsync();

        // Reset context to tenant1 for the query
        _mockTenantContext.TenantId = _tenantId1;

        // Act
        var result = await _repository.GetByUserAsync(_userId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return empty list when user has no role assignments.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByUserAsync_WhenNoRoleAssignmentsExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByUserAsync(_userId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    #region GetByTeamAsync Tests

    /// <summary>
    /// Test: Should return all role assignments for a team within tenant.
    /// Expected: All role assignments for the specified team are returned with Role navigation property loaded.
    /// </summary>
    [Fact]
    public async Task GetByTeamAsync_WithValidTeam_ShouldReturnRoleAssignments()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = _teamId1,
            TenantId = _tenantId1,
            Name = "Test Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role1 = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Role 1",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role2 = new Role
        {
            Id = _roleId2,
            TenantId = _tenantId1,
            Name = "Role 2",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment1 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = null,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment2 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId2,
            UserId = null,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        _context.Roles.AddRange(role1, role2);
        _context.RoleAssignments.AddRange(roleAssignment1, roleAssignment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTeamAsync(_teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().OnlyContain(ra => ra.TeamId == _teamId1 && ra.TenantId == _tenantId1);
        result.Should().OnlyContain(ra => ra.Role != null);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - role assignments from different tenant should not be returned.
    /// Expected: Only role assignments from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByTeamAsync_WhenRoleAssignmentsInDifferentTenant_ShouldReturnOnlyTenantAssignments()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team1 = new Team
        {
            Id = _teamId1,
            TenantId = _tenantId1,
            Name = "Team Tenant 1",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var team2 = new Team
        {
            Id = _teamId2,
            TenantId = _tenantId2,
            Name = "Team Tenant 2",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role1 = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Role Tenant 1",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role2 = new Role
        {
            Id = _roleId2,
            TenantId = _tenantId2,
            Name = "Role Tenant 2",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment1 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = null,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment2 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            RoleId = _roleId2,
            UserId = null,
            TeamId = _teamId2,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Save entities for tenant1 first
        _context.Teams.Add(team1);
        _context.Roles.Add(role1);
        _context.RoleAssignments.Add(roleAssignment1);
        await _context.SaveChangesAsync();

        // Now save entities for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Teams.Add(team2);
        _context.Roles.Add(role2);
        _context.RoleAssignments.Add(roleAssignment2);
        await _context.SaveChangesAsync();

        // Reset context to tenant1 for the query
        _mockTenantContext.TenantId = _tenantId1;

        // Act
        var result = await _repository.GetByTeamAsync(_teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return empty list when team has no role assignments.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByTeamAsync_WhenNoRoleAssignmentsExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByTeamAsync(_teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    #region GetByRoleAsync Tests

    /// <summary>
    /// Test: Should return all role assignments for a role within tenant.
    /// Expected: All role assignments for the specified role are returned with User and Team navigation properties loaded.
    /// </summary>
    [Fact]
    public async Task GetByRoleAsync_WithValidRole_ShouldReturnRoleAssignments()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var team = new Team
        {
            Id = _teamId1,
            TenantId = _tenantId1,
            Name = "Test Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Test Role",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment1 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment2 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = null,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Teams.Add(team);
        _context.Roles.Add(role);
        _context.RoleAssignments.AddRange(roleAssignment1, roleAssignment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByRoleAsync(_roleId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().OnlyContain(ra => ra.RoleId == _roleId1 && ra.TenantId == _tenantId1);
        result.Should().Contain(ra => ra.User != null);
        result.Should().Contain(ra => ra.Team != null);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - role assignments from different tenant should not be returned.
    /// Expected: Only role assignments from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByRoleAsync_WhenRoleAssignmentsInDifferentTenant_ShouldReturnOnlyTenantAssignments()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var user1 = new User
        {
            Id = _userId1,
            TenantId = _tenantId1,
            Email = "user1@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var user2 = new User
        {
            Id = _userId2,
            TenantId = _tenantId2,
            Email = "user2@test.com",
            FirstName = "Jane",
            LastName = "Smith",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role1 = new Role
        {
            Id = _roleId1,
            TenantId = _tenantId1,
            Name = "Role Tenant 1",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var role2 = new Role
        {
            Id = _roleId2,
            TenantId = _tenantId2,
            Name = "Role Tenant 2",
            Description = "Test Description",
            IsSystemRole = false,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment1 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            RoleId = _roleId1,
            UserId = _userId1,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var roleAssignment2 = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            RoleId = _roleId2,
            UserId = _userId2,
            TeamId = null,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Save entities for tenant1 first
        _context.Users.Add(user1);
        _context.Roles.Add(role1);
        _context.RoleAssignments.Add(roleAssignment1);
        await _context.SaveChangesAsync();

        // Now save entities for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Users.Add(user2);
        _context.Roles.Add(role2);
        _context.RoleAssignments.Add(roleAssignment2);
        await _context.SaveChangesAsync();

        // Reset context to tenant1 for the query
        _mockTenantContext.TenantId = _tenantId1;

        // Act
        var result = await _repository.GetByRoleAsync(_roleId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return empty list when role has no assignments.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByRoleAsync_WhenNoRoleAssignmentsExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByRoleAsync(_roleId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}
