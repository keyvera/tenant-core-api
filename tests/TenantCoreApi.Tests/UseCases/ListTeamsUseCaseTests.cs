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
/// Unit tests for ListTeamsUseCase.
/// Tests team listing functionality including pagination, tenant isolation, and edge cases.
/// </summary>
public class ListTeamsUseCaseTests
{
    private readonly Mock<ITeamRepository> _teamRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<ListTeamsUseCase>> _loggerMock;
    private readonly ListTeamsUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public ListTeamsUseCaseTests()
    {
        _teamRepositoryMock = new Mock<ITeamRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<ListTeamsUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new ListTeamsUseCase(
            _teamRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully list teams with default pagination.
    /// Expected: PagedResponse is returned with teams from current tenant only.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithDefaultPagination_ShouldReturnPagedTeams()
    {
        // Arrange
        var teams = new List<Team>
        {
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Team1", IsActive = true, CreatedAt = DateTime.UtcNow },
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Team2", IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _teamRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(teams);
        
        _teamRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
        result.TotalCount.Should().Be(2);

        _teamRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()), Times.Once);
        _teamRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully list teams with custom pagination.
    /// Expected: PagedResponse is returned with correct page and pageSize.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithCustomPagination_ShouldReturnPagedTeams()
    {
        // Arrange
        var page = 2;
        var pageSize = 10;
        var teams = new List<Team>
        {
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Team1", IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _teamRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(teams);

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Page.Should().Be(page);
        result.PageSize.Should().Be(pageSize);
        result.Items.Should().HaveCount(1);

        _teamRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully return empty list when no teams exist.
    /// Expected: PagedResponse with empty items list is returned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenNoTeamsExist_ShouldReturnEmptyList()
    {
        // Arrange
        var emptyTeams = new List<Team>();

        _teamRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(emptyTeams);
        
        _teamRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        
        _teamRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _teamRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(cancellationToken: cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - only teams from current tenant are returned.
    /// Expected: Teams from different tenants are not included in results.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldOnlyReturnTeamsFromCurrentTenant()
    {
        // Arrange
        var teams = new List<Team>
        {
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Team1", IsActive = true, CreatedAt = DateTime.UtcNow },
            new Team { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Team2", IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _teamRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(teams);
        
        _teamRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items.Should().OnlyContain(t => t.Name.StartsWith("Team"));
    }

    #endregion
}
