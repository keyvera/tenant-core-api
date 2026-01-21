using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCoreApi.Domain.Entities;
using TenantCoreApi.Infrastructure.Data;
using TenantCoreApi.Infrastructure.Repositories;
using Xunit;

namespace TenantCoreApi.Tests.Repositories;

/// <summary>
/// Unit tests for TeamRepository.
/// Tests repository operations using in-memory database including CRUD operations and tenant isolation.
/// </summary>
public class TeamRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly TeamRepository _repository;
    private readonly Guid _tenantId1;
    private readonly Guid _tenantId2;

    private readonly MockTenantContext _mockTenantContext;

    public TeamRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _mockTenantContext = new MockTenantContext();
        _context = new ApplicationDbContext(options, _mockTenantContext);
        _repository = new TeamRepository(_context, _mockTenantContext);
        _tenantId1 = Guid.NewGuid();
        _tenantId2 = Guid.NewGuid();
    }

    #region GetByIdAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve team by ID within tenant.
    /// Expected: Team is returned when found in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WithValidIdAndTenant_ShouldReturnTeam()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Test Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(team.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(team.Id);
        result.Name.Should().Be(team.Name);
        result.TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return null when team is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenTeamNotFound_ShouldReturnNull()
    {
        // Arrange
        var teamId = Guid.NewGuid();

        // Act
        var result = await _repository.GetByIdAsync(teamId, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team from different tenant should not be returned.
    /// Expected: Null is returned when team belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenTeamInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Team Tenant 2",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(team.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should not return soft-deleted teams.
    /// Expected: Null is returned when team is soft-deleted.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenTeamIsSoftDeleted_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Deleted Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(team.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetByNameAsync Tests

    /// <summary>
    /// Test: Should successfully retrieve team by name within tenant.
    /// Expected: Team is returned when found by name in correct tenant.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WithValidNameAndTenant_ShouldReturnTeam()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Unique Team Name",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByNameAsync("Unique Team Name", _tenantId1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Unique Team Name");
        result.TenantId.Should().Be(_tenantId1);
    }

    /// <summary>
    /// Test: Should return null when team name is not found.
    /// Expected: Null is returned.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WhenTeamNameNotFound_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByNameAsync("Non-existent Team", _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team with same name from different tenant should not be returned.
    /// Expected: Null is returned when team belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task GetByNameAsync_WhenTeamInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Shared Team Name",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByNameAsync("Shared Team Name", _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    /// <summary>
    /// Test: Should successfully create a new team.
    /// Expected: Team is created and returned with generated ID.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidTeam_ShouldCreateTeam()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "New Team",
            Description = "New Team Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        // Act
        var result = await _repository.CreateAsync(team, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(team.Id);
        result.Name.Should().Be(team.Name);

        // Verify team was saved to database
        var savedTeam = await _context.Teams.FindAsync(team.Id);
        savedTeam.Should().NotBeNull();
        savedTeam!.Name.Should().Be("New Team");
    }

    #endregion

    #region UpdateAsync Tests

    /// <summary>
    /// Test: Should successfully update an existing team.
    /// Expected: Team properties are updated in database.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithValidTeam_ShouldUpdateTeam()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Original Name",
            Description = "Original Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        team.Name = "Updated Name";
        team.Description = "Updated Description";
        _mockTenantContext.UserId = "admin"; // Set user ID for audit field
        await _repository.UpdateAsync(team, CancellationToken.None);

        // Assert
        var updatedTeam = await _context.Teams.FindAsync(team.Id);
        updatedTeam.Should().NotBeNull();
        updatedTeam!.Name.Should().Be("Updated Name");
        updatedTeam.Description.Should().Be("Updated Description");
        updatedTeam.UpdatedAt.Should().NotBeNull();
        updatedTeam.UpdatedBy.Should().Be("admin");
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when trying to update team from different tenant.
    /// Expected: Exception is thrown (security fix for cross-tenant data modification).
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithDifferentTenant_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        // First create the team with tenantId2 context
        _mockTenantContext.TenantId = _tenantId2;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2, // Team belongs to tenant2
            Name = "Test Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Now change context to tenantId1 to test cross-tenant update prevention
        _mockTenantContext.TenantId = _tenantId1;

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repository.UpdateAsync(team, CancellationToken.None));
    }

    #endregion

    #region GetByTenantAsync Tests

    /// <summary>
    /// Test: Should return all teams for a tenant with pagination.
    /// Expected: Only teams from specified tenant are returned, ordered by name.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithValidTenant_ShouldReturnTeamsForTenant()
    {
        // Arrange
        var team1 = new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Team A", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };
        var team2 = new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Team B", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };
        var team3 = new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Team C", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };
        var team4 = new Team { Id = Guid.NewGuid(), TenantId = _tenantId2, Name = "Team D", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" };

        // Save teams for tenant1
        _mockTenantContext.TenantId = _tenantId1;
        _context.Teams.AddRange(team1, team2, team3);
        await _context.SaveChangesAsync();

        // Save team for tenant2
        _mockTenantContext.TenantId = _tenantId2;
        _context.Teams.Add(team4);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 0, take: 100, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(3);
        result.Should().OnlyContain(t => t.TenantId == _tenantId1);
        result.Should().BeInAscendingOrder(t => t.Name);
    }

    /// <summary>
    /// Test: Should respect pagination parameters.
    /// Expected: Only requested number of teams are returned with correct skip.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WithPagination_ShouldRespectSkipAndTake()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var teams = new List<Team>
        {
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Team A", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" },
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Team B", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" },
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Team C", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" }
        };

        _context.Teams.AddRange(teams);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 1, take: 1, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Team B");
    }

    /// <summary>
    /// Test: Should not return soft-deleted teams.
    /// Expected: Soft-deleted teams are excluded from results.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_ShouldExcludeSoftDeletedTeams()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var teams = new List<Team>
        {
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Active Team", IsActive = true, IsDeleted = false, CreatedAt = DateTime.UtcNow, CreatedBy = "system" },
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId1, Name = "Deleted Team", IsActive = true, IsDeleted = true, CreatedAt = DateTime.UtcNow, CreatedBy = "system" }
        };

        _context.Teams.AddRange(teams);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 0, take: 100, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Active Team");
    }

    /// <summary>
    /// Test: Should return empty list when tenant has no teams.
    /// Expected: Empty enumerable is returned.
    /// </summary>
    [Fact]
    public async Task GetByTenantAsync_WhenNoTeamsExist_ShouldReturnEmptyList()
    {
        // Act
        var result = await _repository.GetByTenantAsync(_tenantId1, skip: 0, take: 100, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    #endregion

    #region ExistsAsync Tests

    /// <summary>
    /// Test: Should return true when team exists in tenant.
    /// Expected: True is returned for existing team.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenTeamExists_ShouldReturnTrue()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Existing Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(team.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test: Should return false when team does not exist.
    /// Expected: False is returned for non-existent team.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenTeamDoesNotExist_ShouldReturnFalse()
    {
        // Act
        var result = await _repository.ExistsAsync(Guid.NewGuid(), _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when team exists in different tenant.
    /// Expected: False is returned due to tenant isolation.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenTeamInDifferentTenant_ShouldReturnFalse()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId2;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId2,
            Name = "Team Tenant 2",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(team.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return false when team is soft-deleted.
    /// Expected: False is returned for soft-deleted team.
    /// </summary>
    [Fact]
    public async Task ExistsAsync_WhenTeamIsSoftDeleted_ShouldReturnFalse()
    {
        // Arrange
        _mockTenantContext.TenantId = _tenantId1;
        var team = new Team
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId1,
            Name = "Deleted Team",
            Description = "Test Description",
            IsActive = true,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(team.Id, _tenantId1, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}
