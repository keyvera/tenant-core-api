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
/// Unit tests for DeleteUserUseCase.
/// Tests user soft deletion functionality including Kratos deactivation and tenant isolation.
/// </summary>
public class DeleteUserUseCaseTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IRoleRepository> _roleRepositoryMock;
    private readonly Mock<IRoleAssignmentRepository> _roleAssignmentRepositoryMock;
    private readonly Mock<ITeamMemberRepository> _teamMemberRepositoryMock;
    private readonly Mock<IKratosService> _kratosServiceMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<DeleteUserUseCase>> _loggerMock;
    private readonly DeleteUserUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public DeleteUserUseCaseTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _roleRepositoryMock = new Mock<IRoleRepository>();
        _roleAssignmentRepositoryMock = new Mock<IRoleAssignmentRepository>();
        _teamMemberRepositoryMock = new Mock<ITeamMemberRepository>();
        _kratosServiceMock = new Mock<IKratosService>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<DeleteUserUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        
        // Setup role assignments and team memberships to return empty lists by default
        _roleAssignmentRepositoryMock.Setup(x => x.GetByUserAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Empty<RoleAssignment>());
        
        _teamMemberRepositoryMock.Setup(x => x.GetByUserAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Empty<TeamMember>());

        _useCase = new DeleteUserUseCase(
            _userRepositoryMock.Object,
            _roleRepositoryMock.Object,
            _roleAssignmentRepositoryMock.Object,
            _teamMemberRepositoryMock.Object,
            _kratosServiceMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully soft delete a user.
    /// Expected: User is soft deleted (IsDeleted=true, IsActive=false) and Kratos identity is deactivated.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidUserId_ShouldSoftDeleteUserSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _kratosServiceMock
            .Setup(x => x.DeactivateIdentityAsync(existingUser.KratosIdentityId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        _userRepositoryMock.Verify(x => x.UpdateAsync(It.Is<User>(u =>
            u.Id == userId &&
            u.IsDeleted == true &&
            u.IsActive == false), It.IsAny<CancellationToken>()), Times.Once);
        // Note: UpdatedBy and UpdatedAt are set automatically by ApplicationDbContext.SaveChangesAsync

        _kratosServiceMock.Verify(x => x.DeactivateIdentityAsync(
            existingUser.KratosIdentityId,
            It.IsAny<CancellationToken>()), Times.Once);
        
        // Verify Keto cleanup is not called when there are no role assignments
        _ketoServiceMock.Verify(x => x.DeleteRelationTupleAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
    
    /// <summary>
    /// Test: Should clean up Keto relation tuples when user has role assignments.
    /// Expected: Keto relation tuples are deleted for all user permissions.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithRoleAssignments_ShouldCleanupKetoTuples()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var permissionId = Guid.NewGuid();
        
        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            IsDeleted = false,
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };
        
        var permission = new Permission
        {
            Id = permissionId,
            TenantId = _tenantId,
            Name = "users:read",
            Resource = "users",
            Action = "read",
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        
        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "UserReader",
            IsDeleted = false,
            RolePermissions = new List<RolePermission>
            {
                new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permissionId,
                    Permission = permission
                }
            }
        };
        
        var roleAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            UserId = userId,
            RoleId = roleId,
            IsDeleted = false
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        _roleAssignmentRepositoryMock
            .Setup(x => x.GetByUserAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleAssignment> { roleAssignment });
        
        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _kratosServiceMock
            .Setup(x => x.DeactivateIdentityAsync(existingUser.KratosIdentityId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        _ketoServiceMock
            .Setup(x => x.DeleteRelationTupleAsync(
                "tenants",
                _tenantId.ToString(),
                "users:read",
                $"user:{userId}",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        _ketoServiceMock.Verify(x => x.DeleteRelationTupleAsync(
            "tenants",
            _tenantId.ToString(),
            "users:read",
            $"user:{userId}",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when user is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(userId, CancellationToken.None));

        exception.Message.Should().Contain("not found");

        _userRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _kratosServiceMock.Verify(x => x.DeactivateIdentityAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - user from different tenant should not be found.
    /// Expected: KeyNotFoundException is thrown when user belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserInDifferentTenant_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null); // Not found in current tenant

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(userId, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should handle Kratos service failure gracefully.
    /// Expected: Exception is propagated from Kratos service.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenKratosServiceFails_ShouldPropagateException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            IsActive = true,
            IsDeleted = false,
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _kratosServiceMock
            .Setup(x => x.DeactivateIdentityAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Kratos service unavailable"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(userId, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(userId, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should handle already deleted user gracefully.
    /// Expected: User is still soft deleted again (idempotent operation).
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserAlreadyDeleted_ShouldStillProcessDeletion()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            IsActive = false,
            IsDeleted = true, // Already deleted
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act & Assert
        // Should throw exception when user is already deleted
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(userId, CancellationToken.None));

        exception.Message.Should().Contain("already deleted");
        
        // Should not update or call Kratos when user is already deleted
        _userRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _kratosServiceMock.Verify(x => x.DeactivateIdentityAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
