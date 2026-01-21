using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Domain.Entities;
using Xunit;

namespace TenantCoreApi.Tests.UseCases;

/// <summary>
/// Unit tests for CreateTeamUseCase.
/// Tests team creation functionality including validation and tenant isolation.
/// </summary>
public class CreateTeamUseCaseTests
{
    private readonly Mock<ITeamRepository> _teamRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<CreateTeamUseCase>> _loggerMock;
    private readonly CreateTeamUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public CreateTeamUseCaseTests()
    {
        _teamRepositoryMock = new Mock<ITeamRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<CreateTeamUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new CreateTeamUseCase(
            _teamRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully create a team with all fields.
    /// Expected: Team is created in database with all properties set correctly.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldCreateTeamSuccessfully()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = "Test Description"
        };

        var teamId = Guid.NewGuid();

        _teamRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null);

        _teamRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Team>(), It.IsAny<CancellationToken>()))
            .Callback<Team, CancellationToken>((team, ct) => { team.Id = teamId; })
            .ReturnsAsync((Team team, CancellationToken ct) => team);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(teamId);
        result.Name.Should().Be(request.Name);
        result.Description.Should().Be(request.Description);
        result.IsActive.Should().BeTrue();

        _teamRepositoryMock.Verify(x => x.CreateAsync(It.Is<Team>(t =>
            t.Name == request.Name &&
            t.Description == request.Description &&
            t.TenantId == _tenantId &&
            t.IsActive == true), It.IsAny<CancellationToken>()), Times.Once);
        // Note: CreatedBy is set automatically by ApplicationDbContext.SaveChangesAsync
    }

    /// <summary>
    /// Test: Should successfully create a team with minimal required fields.
    /// Expected: Team is created with only name populated.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithMinimalRequest_ShouldCreateTeamSuccessfully()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Minimal Team"
        };

        var teamId = Guid.NewGuid();

        _teamRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null);

        _teamRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Team>(), It.IsAny<CancellationToken>()))
            .Callback<Team, CancellationToken>((team, ct) => { team.Id = teamId; })
            .ReturnsAsync((Team team, CancellationToken ct) => team);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when team with same name already exists.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamAlreadyExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Existing Team",
            Description = "Test Description"
        };

        var existingTeam = new Team
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            TenantId = _tenantId
        };

        _teamRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTeam);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        exception.Message.Should().Contain("already exists");

        _teamRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<Team>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team"
        };

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _teamRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(request, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - team from different tenant should not conflict.
    /// Expected: Team is created successfully even if name exists in different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamNameExistsInDifferentTenant_ShouldCreateTeamSuccessfully()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = "Test Description"
        };

        var teamId = Guid.NewGuid();

        // Team with same name exists in different tenant - should not conflict
        _teamRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null); // Not found in current tenant

        _teamRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Team>(), It.IsAny<CancellationToken>()))
            .Callback<Team, CancellationToken>((team, ct) => { team.Id = teamId; })
            .ReturnsAsync((Team team, CancellationToken ct) => team);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
    }

    #endregion
}
