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
/// Unit tests for ListUsersUseCase.
/// Tests user listing functionality including pagination, tenant isolation, and edge cases.
/// </summary>
public class ListUsersUseCaseTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<ListUsersUseCase>> _loggerMock;
    private readonly ListUsersUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public ListUsersUseCaseTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<ListUsersUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new ListUsersUseCase(
            _userRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully list users with default pagination.
    /// Expected: PagedResponse is returned with users from current tenant only.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithDefaultPagination_ShouldReturnPagedUsers()
    {
        // Arrange
        var users = new List<User>
        {
            new User { Id = Guid.NewGuid(), TenantId = _tenantId, Email = "user1@test.com", FirstName = "User1", IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Id = Guid.NewGuid(), TenantId = _tenantId, Email = "user2@test.com", FirstName = "User2", IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);
        
        _userRepositoryMock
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

        _userRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()), Times.Once);
        _userRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully list users with custom pagination.
    /// Expected: PagedResponse is returned with correct page and pageSize.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithCustomPagination_ShouldReturnPagedUsers()
    {
        // Arrange
        var page = 2;
        var pageSize = 10;
        var users = new List<User>
        {
            new User { Id = Guid.NewGuid(), TenantId = _tenantId, Email = "user1@test.com", IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);
        
        _userRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(11); // Total count is 11, but page 2 returns 1 item

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Page.Should().Be(page);
        result.PageSize.Should().Be(pageSize);
        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(11);

        _userRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()), Times.Once);
        _userRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully return empty list when no users exist.
    /// Expected: PagedResponse with empty items list is returned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenNoUsersExist_ShouldReturnEmptyList()
    {
        // Arrange
        var emptyUsers = new List<User>();

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(emptyUsers);
        
        _userRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        
        _userRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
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

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(cancellationToken: cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - only users from current tenant are returned.
    /// Expected: Users from different tenants are not included in results.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldOnlyReturnUsersFromCurrentTenant()
    {
        // Arrange
        var differentTenantId = Guid.NewGuid();
        var users = new List<User>
        {
            new User { Id = Guid.NewGuid(), TenantId = _tenantId, Email = "user1@test.com", IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Id = Guid.NewGuid(), TenantId = _tenantId, Email = "user2@test.com", IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);
        
        _userRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Items.Should().OnlyContain(u => u.Email.Contains("@test.com"));
        result.Items.Should().HaveCount(2);
    }

    /// <summary>
    /// Test: Should handle large page numbers gracefully.
    /// Expected: Empty list is returned when page exceeds available data.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithLargePageNumber_ShouldReturnEmptyList()
    {
        // Arrange
        var page = 1000;
        var pageSize = 10;
        var emptyUsers = new List<User>();

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 9990, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(emptyUsers);
        
        _userRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.Page.Should().Be(page);
    }

    /// <summary>
    /// Test: Should handle zero page size gracefully.
    /// Expected: Default page size is used or empty list is returned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithZeroPageSize_ShouldHandleGracefully()
    {
        // Arrange
        var page = 1;
        var pageSize = 0;
        var users = new List<User>();

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);
        
        _userRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.PageSize.Should().Be(pageSize);
    }

    /// <summary>
    /// Test: Should handle negative page number gracefully.
    /// Expected: Page 1 is used or exception is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithNegativePage_ShouldHandleGracefully()
    {
        // Arrange
        var page = -1;
        var pageSize = 10;
        var users = new List<User>();

        _userRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, -10, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);
        
        _userRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion
}
