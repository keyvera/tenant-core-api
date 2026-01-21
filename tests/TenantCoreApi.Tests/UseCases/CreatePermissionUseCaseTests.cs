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
/// Unit tests for CreatePermissionUseCase.
/// Tests permission creation functionality including validation and duplicate name prevention.
/// </summary>
public class CreatePermissionUseCaseTests
{
    private readonly Mock<IPermissionRepository> _permissionRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<CreatePermissionUseCase>> _loggerMock;
    private readonly CreatePermissionUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public CreatePermissionUseCaseTests()
    {
        _permissionRepositoryMock = new Mock<IPermissionRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<CreatePermissionUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new CreatePermissionUseCase(
            _permissionRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully create a permission with all fields.
    /// Expected: Permission is created in database with all properties set correctly.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldCreatePermissionSuccessfully()
    {
        // Arrange
        var name = "test.permission";
        var resource = "test-resource";
        var action = "read";
        var description = "Test Description";

        var permissionId = Guid.NewGuid();

        _permissionRepositoryMock
            .Setup(x => x.GetByNameAsync(name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permission?)null);

        _permissionRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Permission>(), It.IsAny<CancellationToken>()))
            .Callback<Permission, CancellationToken>((permission, ct) => { permission.Id = permissionId; })
            .ReturnsAsync((Permission permission, CancellationToken ct) => permission);

        // Act
        var result = await _useCase.ExecuteAsync(name, resource, action, description, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(permissionId);
        result.Name.Should().Be(name);
        result.Resource.Should().Be(resource);
        result.Action.Should().Be(action);
        result.Description.Should().Be(description);

        _permissionRepositoryMock.Verify(x => x.CreateAsync(It.Is<Permission>(p =>
            p.Name == name &&
            p.Resource == resource &&
            p.Action == action &&
            p.Description == description &&
            p.TenantId == _tenantId &&
            p.IsSystemPermission == false), It.IsAny<CancellationToken>()), Times.Once);
        // Note: CreatedBy is set automatically by ApplicationDbContext.SaveChangesAsync
    }

    /// <summary>
    /// Test: Should successfully create a permission with minimal required fields.
    /// Expected: Permission is created with only name, resource, and action.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithMinimalRequest_ShouldCreatePermissionSuccessfully()
    {
        // Arrange
        var name = "test.permission";
        var resource = "test-resource";
        var action = "read";

        var permissionId = Guid.NewGuid();

        _permissionRepositoryMock
            .Setup(x => x.GetByNameAsync(name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permission?)null);

        _permissionRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Permission>(), It.IsAny<CancellationToken>()))
            .Callback<Permission, CancellationToken>((permission, ct) => { permission.Id = permissionId; })
            .ReturnsAsync((Permission permission, CancellationToken ct) => permission);

        // Act
        var result = await _useCase.ExecuteAsync(name, resource, action, null, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(name);
        result.Resource.Should().Be(resource);
        result.Action.Should().Be(action);
        result.Description.Should().BeNull();
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when permission with same name already exists.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenPermissionAlreadyExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var name = "existing.permission";
        var resource = "test-resource";
        var action = "read";

        var existingPermission = new Permission
        {
            Id = Guid.NewGuid(),
            Name = name,
            TenantId = _tenantId
        };

        _permissionRepositoryMock
            .Setup(x => x.GetByNameAsync(name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingPermission);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(name, resource, action, null, CancellationToken.None));

        exception.Message.Should().Contain("already exists");

        _permissionRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<Permission>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var name = "test.permission";
        var resource = "test-resource";
        var action = "read";

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _permissionRepositoryMock
            .Setup(x => x.GetByNameAsync(name, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(name, resource, action, null, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - permission from different tenant should not conflict.
    /// Expected: Permission is created successfully even if name exists in different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenPermissionNameExistsInDifferentTenant_ShouldCreatePermissionSuccessfully()
    {
        // Arrange
        var name = "test.permission";
        var resource = "test-resource";
        var action = "read";

        var permissionId = Guid.NewGuid();

        // Permission with same name exists in different tenant - should not conflict
        _permissionRepositoryMock
            .Setup(x => x.GetByNameAsync(name, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permission?)null); // Not found in current tenant

        _permissionRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Permission>(), It.IsAny<CancellationToken>()))
            .Callback<Permission, CancellationToken>((permission, ct) => { permission.Id = permissionId; })
            .ReturnsAsync((Permission permission, CancellationToken ct) => permission);

        // Act
        var result = await _useCase.ExecuteAsync(name, resource, action, null, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(name);
    }

    #endregion
}
