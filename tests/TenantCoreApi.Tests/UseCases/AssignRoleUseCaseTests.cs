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
/// Unit tests for AssignRoleUseCase.
/// Tests role assignment functionality including user and team assignments, Keto integration, and validation.
/// </summary>
public class AssignRoleUseCaseTests
{
    private readonly Mock<IRoleRepository> _roleRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ITeamRepository> _teamRepositoryMock;
    private readonly Mock<IRoleAssignmentRepository> _roleAssignmentRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ITransactionManager> _transactionManagerMock;
    private readonly Mock<ILogger<AssignRoleUseCase>> _loggerMock;
    private readonly AssignRoleUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public AssignRoleUseCaseTests()
    {
        _roleRepositoryMock = new Mock<IRoleRepository>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _teamRepositoryMock = new Mock<ITeamRepository>();
        _roleAssignmentRepositoryMock = new Mock<IRoleAssignmentRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _transactionManagerMock = new Mock<ITransactionManager>();
        _loggerMock = new Mock<ILogger<AssignRoleUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        // Individual tests can override this if needed
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        
        // Setup transaction manager mocks
        _transactionManagerMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _transactionManagerMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _transactionManagerMock.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _useCase = new AssignRoleUseCase(
            _roleRepositoryMock.Object,
            _userRepositoryMock.Object,
            _teamRepositoryMock.Object,
            _roleAssignmentRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _transactionManagerMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully assign role to a user.
    /// Expected: Role assignment is created and Keto relation tuples are created for all permissions.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidUserAssignment_ShouldAssignRoleSuccessfully()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var permissionId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "TestRole",
            RolePermissions = new List<RolePermission>
            {
                new RolePermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = roleId,
                    PermissionId = permissionId,
                    Permission = new Permission
                    {
                        Id = permissionId,
                        Name = "test.permission",
                        Resource = "resource",
                        Action = "action"
                    }
                }
            }
        };

        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _roleAssignmentRepositoryMock
            .Setup(x => x.GetByUserAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleAssignment>());

        _roleAssignmentRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<RoleAssignment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoleAssignment ra, CancellationToken ct) => ra);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None);

        // Assert
        _roleAssignmentRepositoryMock.Verify(x => x.CreateAsync(It.Is<RoleAssignment>(ra =>
            ra.RoleId == roleId &&
            ra.UserId == userId &&
            ra.TeamId == null &&
            ra.TenantId == _tenantId), It.IsAny<CancellationToken>()), Times.Once);

        _ketoServiceMock.Verify(x => x.CreateRelationTupleAsync(
            "tenants",
            It.IsAny<string>(),
            "test.permission",
            $"user:{userId}",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully assign role to a team.
    /// Expected: Role assignment is created and Keto relation tuples are created for all permissions.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidTeamAssignment_ShouldAssignRoleSuccessfully()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var permissionId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "TestRole",
            RolePermissions = new List<RolePermission>
            {
                new RolePermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = roleId,
                    PermissionId = permissionId,
                    Permission = new Permission
                    {
                        Id = permissionId,
                        Name = "test.permission",
                        Resource = "resource",
                        Action = "action"
                    }
                }
            }
        };

        var team = new Team
        {
            Id = teamId,
            TenantId = _tenantId,
            Name = "TestTeam"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team);

        _roleAssignmentRepositoryMock
            .Setup(x => x.GetByTeamAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleAssignment>());

        _roleAssignmentRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<RoleAssignment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoleAssignment ra, CancellationToken ct) => ra);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(roleId, null, teamId, CancellationToken.None);

        // Assert
        _roleAssignmentRepositoryMock.Verify(x => x.CreateAsync(It.Is<RoleAssignment>(ra =>
            ra.RoleId == roleId &&
            ra.UserId == null &&
            ra.TeamId == teamId &&
            ra.TenantId == _tenantId), It.IsAny<CancellationToken>()), Times.Once);

        _ketoServiceMock.Verify(x => x.CreateRelationTupleAsync(
            "tenants",
            It.IsAny<string>(),
            "test.permission",
            $"team:{teamId}",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when both userId and teamId are provided.
    /// Expected: ArgumentException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenBothUserAndTeamProvided_ShouldThrowArgumentException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => 
            _useCase.ExecuteAsync(roleId, userId, teamId, CancellationToken.None));

        exception.Message.Should().Contain("both user and team");
    }

    /// <summary>
    /// Test: Should throw exception when neither userId nor teamId is provided.
    /// Expected: ArgumentException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenNeitherUserNorTeamProvided_ShouldThrowArgumentException()
    {
        // Arrange
        var roleId = Guid.NewGuid();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => 
            _useCase.ExecuteAsync(roleId, null, null, CancellationToken.None));

        exception.Message.Should().Contain("Must specify");
    }

    /// <summary>
    /// Test: Should throw exception when role is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenRoleNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Role?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None));

        exception.Message.Should().Contain("not found");
    }

    /// <summary>
    /// Test: Should throw exception when user is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "TestRole"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None));

        exception.Message.Should().Contain("not found");
    }

    /// <summary>
    /// Test: Should throw exception when team is not found.
    /// Expected: KeyNotFoundException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamNotFound_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "TestRole"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(roleId, null, teamId, CancellationToken.None));

        exception.Message.Should().Contain("not found");
    }

    /// <summary>
    /// Test: Should throw exception when role assignment already exists.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenAssignmentAlreadyExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "TestRole"
        };

        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com"
        };

        var existingAssignment = new RoleAssignment
        {
            Id = Guid.NewGuid(),
            RoleId = roleId,
            UserId = userId,
            TenantId = _tenantId,
            IsDeleted = false
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _roleAssignmentRepositoryMock
            .Setup(x => x.GetByUserAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleAssignment> { existingAssignment });

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None));

        exception.Message.Should().Contain("already exists");
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(roleId, userId, null, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should handle role with multiple permissions.
    /// Expected: Keto relation tuples are created for all permissions.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithMultiplePermissions_ShouldCreateAllKetoTuples()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var permission1Id = Guid.NewGuid();
        var permission2Id = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "TestRole",
            RolePermissions = new List<RolePermission>
            {
                new RolePermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = roleId,
                    PermissionId = permission1Id,
                    Permission = new Permission { Id = permission1Id, Name = "permission1", Resource = "r1", Action = "a1" }
                },
                new RolePermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = roleId,
                    PermissionId = permission2Id,
                    Permission = new Permission { Id = permission2Id, Name = "permission2", Resource = "r2", Action = "a2" }
                }
            }
        };

        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _roleAssignmentRepositoryMock
            .Setup(x => x.GetByUserAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleAssignment>());

        _roleAssignmentRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<RoleAssignment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoleAssignment ra, CancellationToken ct) => ra);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None);

        // Assert
        _ketoServiceMock.Verify(x => x.CreateRelationTupleAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when role belongs to different tenant (defense in depth).
    /// Expected: UnauthorizedAccessException is thrown when role's TenantId doesn't match current tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenRoleTenantIdMismatch_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = otherTenantId, // Role belongs to different tenant
            Name = "Other Tenant Role"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role); // Repository returns role (shouldn't happen, but defense in depth)

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None));

        exception.Message.Should().Contain("does not belong to current tenant");

        _roleAssignmentRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<RoleAssignment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when user belongs to different tenant (defense in depth).
    /// Expected: UnauthorizedAccessException is thrown when user's TenantId doesn't match current tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserTenantIdMismatch_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "Test Role"
        };

        var user = new User
        {
            Id = userId,
            TenantId = otherTenantId, // User belongs to different tenant
            Email = "user@test.com"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user); // Repository returns user (shouldn't happen, but defense in depth)

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            _useCase.ExecuteAsync(roleId, userId, null, CancellationToken.None));

        exception.Message.Should().Contain("does not belong to current tenant");

        _roleAssignmentRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<RoleAssignment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw UnauthorizedAccessException when team belongs to different tenant (defense in depth).
    /// Expected: UnauthorizedAccessException is thrown when team's TenantId doesn't match current tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTeamTenantIdMismatch_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var role = new Role
        {
            Id = roleId,
            TenantId = _tenantId,
            Name = "Test Role"
        };

        var team = new Team
        {
            Id = teamId,
            TenantId = otherTenantId, // Team belongs to different tenant
            Name = "Other Tenant Team"
        };

        _roleRepositoryMock
            .Setup(x => x.GetByIdAsync(roleId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role);

        _teamRepositoryMock
            .Setup(x => x.GetByIdAsync(teamId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(team); // Repository returns team (shouldn't happen, but defense in depth)

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            _useCase.ExecuteAsync(roleId, null, teamId, CancellationToken.None));

        exception.Message.Should().Contain("does not belong to current tenant");

        _roleAssignmentRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<RoleAssignment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
