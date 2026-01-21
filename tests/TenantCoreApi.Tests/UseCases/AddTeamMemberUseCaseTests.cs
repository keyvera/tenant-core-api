using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Domain.Entities;
using Xunit;

namespace TenantCoreApi.Tests.UseCases;

/// <summary>
/// Unit tests for AddTeamMemberUseCase.
/// Tests team member addition functionality including validation and duplicate prevention.
/// </summary>
public class AddTeamMemberUseCaseTests
{
    private readonly Mock<ITeamRepository> _teamRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ITeamMemberRepository> _teamMemberRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<AddTeamMemberUseCase>> _loggerMock;
    private readonly AddTeamMemberUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public AddTeamMemberUseCaseTests()
    {
        _teamRepositoryMock = new Mock<ITeamRepository>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _teamMemberRepositoryMock = new Mock<ITeamMemberRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<AddTeamMemberUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new AddTeamMemberUseCase(
            _teamRepositoryMock.Object,
            _userRepositoryMock.Object,
            _teamMemberRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully add a member to a team.
    /// Expected: TeamMember is created in database.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidTeamAndUser_ShouldAddMemberSuccessfully()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var team = new Team
        {
            Id = teamId,
            TenantId = _tenantId,
            Name = "Test Team"
        };

        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com"
        };

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TeamMember?)null);

        _teamMemberRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TeamMember tm, CancellationToken ct) => tm);

        // Act
        await _useCase.ExecuteAsync(teamId, userId, CancellationToken.None);

        // Assert
        _teamMemberRepositoryMock.Verify(x => x.CreateAsync(It.Is<TeamMember>(tm =>
            tm.TeamId == teamId &&
            tm.UserId == userId &&
            tm.TenantId == _tenantId), It.IsAny<CancellationToken>()), Times.Once);
        // Note: CreatedBy is set automatically by ApplicationDbContext.SaveChangesAsync
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when team is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("not found");

        _teamMemberRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw exception when user is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var team = new Team
        {
            Id = teamId,
            TenantId = _tenantId,
            Name = "Test Team"
        };

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("not found");

        _teamMemberRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw exception when user is already a member of the team.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserAlreadyMember_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var team = new Team
        {
            Id = teamId,
            TenantId = _tenantId,
            Name = "Test Team"
        };

        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com"
        };

        var existingMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = teamId,
            UserId = userId,
            TenantId = _tenantId
        };

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMember);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("already a member");

        _teamMemberRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(teamId, userId, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team from different tenant should not be found.
    /// Expected: KeyNotFoundException is thrown when team belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamInDifferentTenant_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null); // Not found in current tenant

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when team belongs to different tenant (defense in depth).
    /// Expected: UnauthorizedAccessException is thrown when team's TenantId doesn't match current tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamTenantIdMismatch_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var team = new Team
        {
            Id = teamId,
            TenantId = otherTenantId, // Team belongs to different tenant
            Name = "Other Tenant Team"
        };

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team); // Repository returns team (shouldn't happen, but defense in depth)

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("does not belong to current tenant");

        _teamMemberRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when user belongs to different tenant (defense in depth).
    /// Expected: UnauthorizedAccessException is thrown when user's TenantId doesn't match current tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserTenantIdMismatch_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var team = new Team
        {
            Id = teamId,
            TenantId = _tenantId,
            Name = "Test Team"
        };

        var user = new User
        {
            Id = userId,
            TenantId = otherTenantId, // User belongs to different tenant
            Email = "user@test.com"
        };

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user); // Repository returns user (shouldn't happen, but defense in depth)

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("does not belong to current tenant");

        _teamMemberRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
