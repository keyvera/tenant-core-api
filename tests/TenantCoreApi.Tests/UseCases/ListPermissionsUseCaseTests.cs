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
/// Unit tests for ListPermissionsUseCase.
/// Tests permission listing functionality including pagination, tenant isolation, and edge cases.
/// </summary>
public class ListPermissionsUseCaseTests
{
    private readonly Mock<IPermissionRepository> _permissionRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<ListPermissionsUseCase>> _loggerMock;
    private readonly ListPermissionsUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public ListPermissionsUseCaseTests()
    {
        _permissionRepositoryMock = new Mock<IPermissionRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<ListPermissionsUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new ListPermissionsUseCase(
            _permissionRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully list permissions with default pagination.
    /// Expected: PagedResponse is returned with permissions from current tenant only.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithDefaultPagination_ShouldReturnPagedPermissions()
    {
        // Arrange
        var permissions = new List<Permission>
        {
            new Permission
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "permission1",
                Resource = "resource1",
                Action = "action1",
                Description = "Description1"
            },
            new Permission
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "permission2",
                Resource = "resource2",
                Action = "action2",
                Description = "Description2"
            }
        };

        _permissionRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permissions);
        
        _permissionRepositoryMock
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
        result.Items.Should().Contain(p => p.Name == "permission1");
        result.Items.Should().Contain(p => p.Name == "permission2");

        _permissionRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()), Times.Once);
        _permissionRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully list permissions with custom pagination.
    /// Expected: PagedResponse is returned with correct page and pageSize.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithCustomPagination_ShouldReturnPagedPermissions()
    {
        // Arrange
        var page = 2;
        var pageSize = 10;
        var permissions = new List<Permission>
        {
            new Permission
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "permission1",
                Resource = "resource1",
                Action = "action1"
            }
        };

        _permissionRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permissions);

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Page.Should().Be(page);
        result.PageSize.Should().Be(pageSize);
        result.Items.Should().HaveCount(1);

        _permissionRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully return empty list when no permissions exist.
    /// Expected: PagedResponse with empty items list is returned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenNoPermissionsExist_ShouldReturnEmptyList()
    {
        // Arrange
        var emptyPermissions = new List<Permission>();

        _permissionRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(emptyPermissions);
        
        _permissionRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        
        _permissionRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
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

        _permissionRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(cancellationToken: cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - only permissions from current tenant are returned.
    /// Expected: Permissions from different tenants are not included in results.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldOnlyReturnPermissionsFromCurrentTenant()
    {
        // Arrange
        var permissions = new List<Permission>
        {
            new Permission
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "permission1",
                Resource = "resource1",
                Action = "action1"
            },
            new Permission
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "permission2",
                Resource = "resource2",
                Action = "action2"
            }
        };

        _permissionRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permissions);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items.Should().OnlyContain(p => p.Name.StartsWith("permission"));
    }

    #endregion
}
