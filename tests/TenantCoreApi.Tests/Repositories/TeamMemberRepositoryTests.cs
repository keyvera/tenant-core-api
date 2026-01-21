using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for TeamMemberRepository.
/// Tests repository operations using in-memory database including relationship operations and tenant isolation.
/// </summary>
public class TeamMemberRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly TeamMemberRepository _repository;
    private readonly Guid _tenantId1;
    private readonly Guid _tenantId2;
    private readonly Guid _userId1;
    private readonly Guid _userId2;
    private readonly Guid _teamId1;
    private readonly Guid _teamId2;

    private readonly MockTenantContext _mockTenantContext;

    public TeamMemberRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new TeamMemberRepository(_context, _mockTenantContext);
        _tenantId1 = Guid.NewGuid();
        _tenantId2 = Guid.NewGuid();
        _userId1 = Guid.NewGuid();
        _userId2 = Guid.NewGuid();
        _teamId1 = Guid.NewGuid();
        _teamId2 = Guid.NewGuid();
    }

    #region GetByUserAndTeamAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve team member by user and team within tenant.
    /// Expected: TeamMember is returned when found for user and team in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByUserAndTeamAsync_WithValidUserAndTeam_ShouldReturnTeamMember()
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

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Teams.Add(team);
        _context.TeamMembers.Add(teamMember);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByUserAndTeamAsync(_userId1, _teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(_userId1);
        result.TeamId.Should().Be(_teamId1);
        result.TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return null when team member is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByUserAndTeamAsync_WhenTeamMemberNotFound_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByUserAndTeamAsync(_userId1, _teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team member from different tenant should not be returned.
    /// Expected: Null is returned when team member belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByUserAndTeamAsync_WhenTeamMemberInDifferentTenant_ShouldReturnNull()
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

        var team = new Team
        {
            Id = _teamId1,
            TenantId = _tenantId2,
            Name = "Test Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Teams.Add(team);
        _context.TeamMembers.Add(teamMember);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByUserAndTeamAsync(_userId1, _teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a new team member.
    /// Expected: TeamMember is created and returned with generated ID.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidTeamMember_ShouldCreateTeamMember()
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

        _context.Users.Add(user);
        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(teamMember, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(teamMember.Id);
        result.UserId.Should().Be(_userId1);
        result.TeamId.Should().Be(_teamId1);

        // Verify team member was saved to database
        var savedTeamMember = await _context.TeamMembers.FindAsync(teamMember.Id);
        savedTeamMember.Should().NotBeNull();
        savedTeamMember!.UserId.Should().Be(_userId1);
    }

    #endregion

    #region DeleteAsync Tests

    /// <summary>
    /// Test: Should successfully soft delete a team member.
    /// Expected: TeamMember is soft-deleted (IsDeleted = true) and UpdatedAt is set.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_WithValidTeamMember_ShouldSoftDeleteTeamMember()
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

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Teams.Add(team);
        _context.TeamMembers.Add(teamMember);
        await _context.SaveChangesAsync();

        var beforeDelete = DateTime.UtcNow;

        // Act
        await _repository.DeleteAsync(teamMember, CancellationToken.None);

        // Assert
        var deletedTeamMember = await _context.TeamMembers.FindAsync(teamMember.Id);
        deletedTeamMember.Should().NotBeNull();
        deletedTeamMember!.IsDeleted.Should().BeTrue();
        deletedTeamMember.UpdatedAt.Should().NotBeNull();
        deletedTeamMember.UpdatedAt.Should().BeAfter(beforeDelete);
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when trying to delete team member from different tenant.
    /// Expected: Exception is thrown (security fix for cross-tenant data deletion).
    /// </summary>
    [Fact]
    public async Task DeleteAsync_WithDifferentTenant_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        // First create the team member with tenantId2 context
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

        var team = new Team
        {
            Id = _teamId2,
            TenantId = _tenantId2,
            Name = "Test Team 2",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Team member belongs to tenant2
            UserId = _userId2,
            TeamId = _teamId2,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Teams.Add(team);
        _context.TeamMembers.Add(teamMember);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test cross-tenant deletion prevention
        _mockTenantContext.TenantId = _tenantId1;

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repository.DeleteAsync(teamMember, CancellationToken.None));
    }

    #endregion

    #region GetByTeamAsync Tests

    /// <summary>
    /// Test: Should return all team members for a team within tenant.
    /// Expected: All team members for the specified team are returned with User navigation property loaded.
    /// </summary>
    [Fact]
    public async Task GetByTeamAsync_WithValidTeam_ShouldReturnTeamMembers()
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
            TenantId = _tenantId1,
            Email = "user2@test.com",
            FirstName = "Jane",
            LastName = "Smith",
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

        var teamMember1 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember2 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId2,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.AddRange(user1, user2);
        _context.Teams.Add(team);
        _context.TeamMembers.AddRange(teamMember1, teamMember2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTeamAsync(_teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().OnlyContain(tm => tm.TeamId == _teamId1 && tm.TenantId == _tenantId1);
        result.Should().OnlyContain(tm => tm.User != null);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team members from different tenant should not be returned.
    /// Expected: Only team members from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByTeamAsync_WhenTeamMembersInDifferentTenant_ShouldReturnOnlyTenantMembers()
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

        var teamMember1 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember2 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            UserId = _userId2,
            TeamId = _teamId2,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Save entities for tenant1 first
        _context.Users.Add(user1);
        _context.Teams.Add(team1);
        _context.TeamMembers.Add(teamMember1);
        await _context.SaveChangesAsync();

        // Now save entities for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Users.Add(user2);
        _context.Teams.Add(team2);
        _context.TeamMembers.Add(teamMember2);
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
    /// Test: Should return empty list when team has no members.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByTeamAsync_WhenNoMembersExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByTeamAsync(_teamId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    #region GetByUserAsync Tests

    /// <summary>
    /// Test: Should return all teams for a user within tenant.
    /// Expected: All teams the user belongs to are returned with Team navigation property loaded.
    /// </summary>
    [Fact]
    public async Task GetByUserAsync_WithValidUser_ShouldReturnUserTeams()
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

        var team1 = new Team
        {
            Id = _teamId1,
            TenantId = _tenantId1,
            Name = "Team 1",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var team2 = new Team
        {
            Id = _teamId2,
            TenantId = _tenantId1,
            Name = "Team 2",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember1 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember2 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId2,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Users.Add(user);
        _context.Teams.AddRange(team1, team2);
        _context.TeamMembers.AddRange(teamMember1, teamMember2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByUserAsync(_userId1, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().OnlyContain(tm => tm.UserId == _userId1 && tm.TenantId == _tenantId1);
        result.Should().OnlyContain(tm => tm.Team != null);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - teams from different tenant should not be returned.
    /// Expected: Only teams from specified tenant are returned.
    /// </summary>
    [Fact]
    public async Task GetByUserAsync_WhenTeamsInDifferentTenant_ShouldReturnOnlyTenantTeams()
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

        var teamMember1 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            UserId = _userId1,
            TeamId = _teamId1,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        var teamMember2 = new TeamMember
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            UserId = _userId2,
            TeamId = _teamId2,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Save entities for tenant1 first
        _context.Users.Add(user1);
        _context.Teams.Add(team1);
        _context.TeamMembers.Add(teamMember1);
        await _context.SaveChangesAsync();

        // Now save entities for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Users.Add(user2);
        _context.Teams.Add(team2);
        _context.TeamMembers.Add(teamMember2);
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
    /// Test: Should return empty list when user has no teams.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByUserAsync_WhenNoTeamsExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByUserAsync(_userId1, _tenantId1, CancellationToken.None);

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
