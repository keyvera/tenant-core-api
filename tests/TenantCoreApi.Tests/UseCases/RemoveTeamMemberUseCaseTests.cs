using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Domain.Entities;
using System.Linq;
using Xunit;

namespace TenantCoreApi.Tests.UseCases;

/// <summary>
/// Unit tests for RemoveTeamMemberUseCase.
/// Tests team member removal functionality including validation and error handling.
/// </summary>
public class RemoveTeamMemberUseCaseTests
{
    private readonly Mock<ITeamMemberRepository> _teamMemberRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IRoleRepository> _roleRepositoryMock;
    private readonly Mock<IRoleAssignmentRepository> _roleAssignmentRepositoryMock;
    private readonly Mock<IKratosService> _kratosServiceMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<RemoveTeamMemberUseCase>> _loggerMock;
    private readonly RemoveTeamMemberUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public RemoveTeamMemberUseCaseTests()
    {
        _teamMemberRepositoryMock = new Mock<ITeamMemberRepository>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _roleRepositoryMock = new Mock<IRoleRepository>();
        _roleAssignmentRepositoryMock = new Mock<IRoleAssignmentRepository>();
        _kratosServiceMock = new Mock<IKratosService>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<RemoveTeamMemberUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        
        // Setup default user repository to return null (user not found) unless explicitly set
        _userRepositoryMock.Setup(x => x.GetByIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        
        // Setup default team memberships to return empty list
        _teamMemberRepositoryMock.Setup(x => x.GetByUserAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Empty<TeamMember>());
        
        // Setup default role assignments to return empty list
        _roleAssignmentRepositoryMock.Setup(x => x.GetByTeamAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Empty<RoleAssignment>());

        _useCase = new RemoveTeamMemberUseCase(
            _teamMemberRepositoryMock.Object,
            _userRepositoryMock.Object,
            _roleRepositoryMock.Object,
            _roleAssignmentRepositoryMock.Object,
            _kratosServiceMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully remove a member from a team.
    /// Expected: TeamMember is deleted from database.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidTeamMember_ShouldRemoveMemberSuccessfully()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = teamId,
            UserId = userId,
            TenantId = _tenantId
        };

        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            KratosIdentityId = "kratos-id-123",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        
        var remainingTeamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = Guid.NewGuid(),
            UserId = userId,
            TenantId = _tenantId
        };

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(teamMember);
        
        _teamMemberRepositoryMock
            .Setup(x => x.DeleteAsync(teamMember, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        
        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TeamMember> { remainingTeamMember });
        
        _kratosServiceMock
            .Setup(x => x.UpdateIdentityTraitsAsync(
                user.KratosIdentityId,
                It.IsAny<IdentityTraits>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(teamId, userId, CancellationToken.None);

        // Assert
        _teamMemberRepositoryMock.Verify(x => x.DeleteAsync(teamMember, It.IsAny<CancellationToken>()), Times.Once);
        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(
            user.KratosIdentityId,
            It.Is<IdentityTraits>(t => 
                t.Email == user.Email &&
                t.TenantId == user.TenantId &&
                t.Teams.Count == 1 &&
                t.Teams.Contains(remainingTeamMember.TeamId.ToString())),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when team member is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamMemberNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TeamMember?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("not a member");

        _teamMemberRepositoryMock.Verify(x => x.DeleteAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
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

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(teamId, userId, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team member from different tenant should not be found.
    /// Expected: KeyNotFoundException is thrown when team member belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamMemberInDifferentTenant_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TeamMember?)null); // Not found in current tenant

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when team member belongs to different tenant (defense in depth).
    /// Expected: UnauthorizedAccessException is thrown when team member's TenantId doesn't match current tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamMemberTenantIdMismatch_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = teamId,
            UserId = userId,
            TenantId = otherTenantId // Team member belongs to different tenant
        };

        _teamMemberRepositoryMock
            .Setup(x => x.GetByUserAndTeamAsync(userId, teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(teamMember); // Repository returns team member (shouldn't happen, but defense in depth)

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            _useCase.ExecuteAsync(teamId, userId, CancellationToken.None));

        exception.Message.Should().Contain("does not belong to current tenant");

        _teamMemberRepositoryMock.Verify(x => x.DeleteAsync(It.IsAny<TeamMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
