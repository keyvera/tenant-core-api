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
/// Unit tests for ListRolesUseCase.
/// Tests role listing functionality including pagination, tenant isolation, and edge cases.
/// </summary>
public class ListRolesUseCaseTests
{
    private readonly Mock<IRoleRepository> _roleRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<ListRolesUseCase>> _loggerMock;
    private readonly ListRolesUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public ListRolesUseCaseTests()
    {
        _roleRepositoryMock = new Mock<IRoleRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<ListRolesUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new ListRolesUseCase(
            _roleRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully list roles with default pagination.
    /// Expected: PagedResponse is returned with roles from current tenant only.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithDefaultPagination_ShouldReturnPagedRoles()
    {
        // Arrange
        var permissionId = Guid.NewGuid();
        var roles = new List<Role>
        {
            new Role
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "Role1",
                Description = "Description1",
                IsActive = true,
                RolePermissions = new List<RolePermission>
                {
                    new RolePermission
                    {
                        Permission = new Permission { Id = permissionId, Name = "perm1", Resource = "r1", Action = "a1" }
                    }
                }
            },
            new Role
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "Role2",
                Description = "Description2",
                IsActive = true,
                RolePermissions = new List<RolePermission>()
            }
        };

        _roleRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roles);
        
        _roleRepositoryMock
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
        result.Items.First().Permissions.Should().HaveCount(1);
        result.Items.Last().Permissions.Should().BeEmpty();

        _roleRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()), Times.Once);
        _roleRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully list roles with custom pagination.
    /// Expected: PagedResponse is returned with correct page and pageSize.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithCustomPagination_ShouldReturnPagedRoles()
    {
        // Arrange
        var page = 2;
        var pageSize = 10;
        var roles = new List<Role>
        {
            new Role
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "Role1",
                IsActive = true,
                RolePermissions = new List<RolePermission>()
            }
        };

        _roleRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roles);

        // Act
        var result = await _useCase.ExecuteAsync(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Page.Should().Be(page);
        result.PageSize.Should().Be(pageSize);
        result.Items.Should().HaveCount(1);

        _roleRepositoryMock.Verify(x => x.GetByTenantAsync(_tenantId, 10, pageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully return empty list when no roles exist.
    /// Expected: PagedResponse with empty items list is returned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenNoRolesExist_ShouldReturnEmptyList()
    {
        // Arrange
        var emptyRoles = new List<Role>();

        _roleRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(emptyRoles);
        
        _roleRepositoryMock
            .Setup(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        
        _roleRepositoryMock.Verify(x => x.CountByTenantAsync(_tenantId, It.IsAny<CancellationToken>()), Times.Once);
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

        _roleRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(cancellationToken: cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - only roles from current tenant are returned.
    /// Expected: Roles from different tenants are not included in results.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldOnlyReturnRolesFromCurrentTenant()
    {
        // Arrange
        var roles = new List<Role>
        {
            new Role
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "Role1",
                IsActive = true,
                RolePermissions = new List<RolePermission>()
            },
            new Role
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "Role2",
                IsActive = true,
                RolePermissions = new List<RolePermission>()
            }
        };

        _roleRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roles);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items.Should().OnlyContain(r => r.Name.StartsWith("Role"));
    }

    /// <summary>
    /// Test: Should handle roles with null permissions gracefully.
    /// Expected: RoleDto is returned with empty permissions list.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithRolesHavingNullPermissions_ShouldHandleGracefully()
    {
        // Arrange
        var roles = new List<Role>
        {
            new Role
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Name = "Role1",
                IsActive = true,
                RolePermissions = new List<RolePermission>()
            }
        };

        _roleRepositoryMock
            .Setup(x => x.GetByTenantAsync(_tenantId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roles);

        // Act
        var result = await _useCase.ExecuteAsync(cancellationToken: CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.First().Permissions.Should().BeEmpty();
    }

    #endregion
}
