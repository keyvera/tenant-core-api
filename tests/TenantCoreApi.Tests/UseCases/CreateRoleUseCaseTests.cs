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
/// Unit tests for CreateRoleUseCase.
/// Tests role creation functionality including permission assignment and duplicate name validation.
/// </summary>
public class CreateRoleUseCaseTests
{
    private readonly Mock<IRoleRepository> _roleRepositoryMock;
    private readonly Mock<IPermissionRepository> _permissionRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<CreateRoleUseCase>> _loggerMock;
    private readonly CreateRoleUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public CreateRoleUseCaseTests()
    {
        _roleRepositoryMock = new Mock<IRoleRepository>();
        _permissionRepositoryMock = new Mock<IPermissionRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<CreateRoleUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new CreateRoleUseCase(
            _roleRepositoryMock.Object,
            _permissionRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully create a role without permissions.
    /// Expected: Role is created in database with no permissions assigned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidRequestWithoutPermissions_ShouldCreateRoleSuccessfully()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "TestRole",
            Description = "Test Description"
        };

        var roleId = Guid.NewGuid();

        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Role?)null);

        _roleRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()))
            .Callback<Role, CancellationToken>((role, ct) => { role.Id = roleId; })
            .ReturnsAsync((Role role, CancellationToken ct) => role);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(roleId);
        result.Name.Should().Be(request.Name);
        result.Description.Should().Be(request.Description);
        result.IsSystemRole.Should().BeFalse();
        result.IsActive.Should().BeTrue();
        result.Permissions.Should().BeEmpty();

        _roleRepositoryMock.Verify(x => x.CreateAsync(It.Is<Role>(r =>
            r.Name == request.Name &&
            r.Description == request.Description &&
            r.TenantId == _tenantId &&
            r.IsSystemRole == false &&
            r.IsActive == true), It.IsAny<CancellationToken>()), Times.Once);
        // Note: CreatedBy is set automatically by ApplicationDbContext.SaveChangesAsync
    }

    /// <summary>
    /// Test: Should successfully create a role with permissions.
    /// Expected: Role is created with specified permissions assigned.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidRequestWithPermissions_ShouldCreateRoleWithPermissions()
    {
        // Arrange
        var permission1Id = Guid.NewGuid();
        var permission2Id = Guid.NewGuid();
        var request = new CreateRoleRequest
        {
            Name = "TestRole",
            Description = "Test Description",
            PermissionIds = new List<Guid> { permission1Id, permission2Id }
        };

        var permissions = new List<Permission>
        {
            new Permission { Id = permission1Id, TenantId = _tenantId, Name = "Permission1", Resource = "resource1", Action = "action1" },
            new Permission { Id = permission2Id, TenantId = _tenantId, Name = "Permission2", Resource = "resource2", Action = "action2" }
        };

        var roleId = Guid.NewGuid();

        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Role?)null);

        _permissionRepositoryMock
            .Setup(x => x.GetByIdsAsync(request.PermissionIds, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permissions);

        _roleRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()))
            .Callback<Role, CancellationToken>((role, ct) => 
            { 
                role.Id = roleId;
                // Set up navigation properties for RolePermissions
                foreach (var rp in role.RolePermissions)
                {
                    rp.Permission = permissions.First(p => p.Id == rp.PermissionId);
                }
            })
            .ReturnsAsync((Role role, CancellationToken ct) => role);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Permissions.Should().HaveCount(2);
        result.Permissions.Should().Contain(p => p.Id == permission1Id);
        result.Permissions.Should().Contain(p => p.Id == permission2Id);

        _permissionRepositoryMock.Verify(x => x.GetByIdsAsync(request.PermissionIds, _tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when role with same name already exists.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenRoleAlreadyExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "ExistingRole",
            Description = "Test Description"
        };

        var existingRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            TenantId = _tenantId
        };

        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingRole);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        exception.Message.Should().Contain("already exists");

        _roleRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw exception when one or more permissions are not found.
    /// Expected: ArgumentException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenPermissionNotFound_ShouldThrowArgumentException()
    {
        // Arrange
        var permission1Id = Guid.NewGuid();
        var permission2Id = Guid.NewGuid();
        var request = new CreateRoleRequest
        {
            Name = "TestRole",
            Description = "Test Description",
            PermissionIds = new List<Guid> { permission1Id, permission2Id }
        };

        // Only one permission found, but two were requested
        var permissions = new List<Permission>
        {
            new Permission { Id = permission1Id, TenantId = _tenantId, Name = "Permission1", Resource = "resource1", Action = "action1" }
        };

        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Role?)null);

        _permissionRepositoryMock
            .Setup(x => x.GetByIdsAsync(request.PermissionIds, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permissions);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        // SECURITY: Updated error message format to prevent information leakage
        exception.Message.Should().Contain("not found");
        exception.Message.Should().Contain("do not belong to current tenant");
        exception.Message.Should().Contain(permission2Id.ToString()); // Should include the missing permission ID

        _roleRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "TestRole",
            Description = "Test Description"
        };

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(request, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - role from different tenant should not conflict.
    /// Expected: Role is created successfully even if name exists in different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenRoleNameExistsInDifferentTenant_ShouldCreateRoleSuccessfully()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "TestRole",
            Description = "Test Description"
        };

        var roleId = Guid.NewGuid();

        // Role with same name exists in different tenant - should not conflict
        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Role?)null); // Not found in current tenant

        _roleRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()))
            .Callback<Role, CancellationToken>((role, ct) => { role.Id = roleId; })
            .ReturnsAsync((Role role, CancellationToken ct) => role);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
    }

    /// <summary>
    /// Test: Should handle empty permission list gracefully.
    /// Expected: Role is created without permissions.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithEmptyPermissionList_ShouldCreateRoleWithoutPermissions()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "TestRole",
            Description = "Test Description",
            PermissionIds = new List<Guid>()
        };

        var roleId = Guid.NewGuid();

        _roleRepositoryMock
            .Setup(x => x.GetByNameAsync(request.Name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Role?)null);

        _roleRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()))
            .Callback<Role, CancellationToken>((role, ct) => { role.Id = roleId; })
            .ReturnsAsync((Role role, CancellationToken ct) => role);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Permissions.Should().BeEmpty();

        _permissionRepositoryMock.Verify(x => x.GetByIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
