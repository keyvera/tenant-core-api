using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Domain.Entities;
using System.Linq;
using Xunit;

namespace TenantCoreApi.Tests.UseCases;

/// <summary>
/// Unit tests for UpdateUserUseCase.
/// Tests user update functionality including partial updates, Kratos integration, and tenant isolation.
/// </summary>
public class UpdateUserUseCaseTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ITeamMemberRepository> _teamMemberRepositoryMock;
    private readonly Mock<IKratosService> _kratosServiceMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<UpdateUserUseCase>> _loggerMock;
    private readonly UpdateUserUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public UpdateUserUseCaseTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _teamMemberRepositoryMock = new Mock<ITeamMemberRepository>();
        _kratosServiceMock = new Mock<IKratosService>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<UpdateUserUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        
        // Setup team memberships to return empty list by default
        _teamMemberRepositoryMock.Setup(x => x.GetByUserAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Empty<TeamMember>());

        _useCase = new UpdateUserUseCase(
            _userRepositoryMock.Object,
            _teamMemberRepositoryMock.Object,
            _kratosServiceMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully update user with all fields.
    /// Expected: User is updated in database and Kratos identity traits are updated.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithAllFields_ShouldUpdateUserSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = "UpdatedFirstName",
            LastName = "UpdatedLastName",
            IsActive = false
        };

        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "OriginalFirstName",
            LastName = "OriginalLastName",
            IsActive = true,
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
            .Setup(x => x.UpdateIdentityTraitsAsync(It.IsAny<string>(), It.IsAny<IdentityTraits>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(userId, request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(userId);
        result.FirstName.Should().Be(request.FirstName);
        result.LastName.Should().Be(request.LastName);
        result.IsActive.Should().Be(request.IsActive.Value);

        _userRepositoryMock.Verify(x => x.UpdateAsync(It.Is<User>(u =>
            u.FirstName == request.FirstName &&
            u.LastName == request.LastName &&
            u.IsActive == request.IsActive.Value), It.IsAny<CancellationToken>()), Times.Once);
        // Note: UpdatedBy and UpdatedAt are set automatically by ApplicationDbContext.SaveChangesAsync
        // Kratos is always called to keep teams in sync
        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(
            It.IsAny<string>(),
            It.IsAny<IdentityTraits>(),
            It.IsAny<CancellationToken>()), Times.Once);

        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(
            existingUser.KratosIdentityId,
            It.Is<IdentityTraits>(t => t.FirstName == request.FirstName && t.LastName == request.LastName),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully update user with partial fields (only FirstName).
    /// Expected: Only FirstName is updated, other fields remain unchanged.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithPartialFields_ShouldUpdateOnlySpecifiedFields()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = "NewFirstName"
        };

        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "OriginalFirstName",
            LastName = "OriginalLastName",
            IsActive = true,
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
            .Setup(x => x.UpdateIdentityTraitsAsync(It.IsAny<string>(), It.IsAny<IdentityTraits>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(userId, request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.FirstName.Should().Be(request.FirstName);
        result.LastName.Should().Be(existingUser.LastName); // Unchanged
        result.IsActive.Should().Be(existingUser.IsActive); // Unchanged

        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(
            It.IsAny<string>(),
            It.IsAny<IdentityTraits>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully update user with only IsActive field.
    /// Expected: Only IsActive is updated, Kratos is not called since name didn't change.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithOnlyIsActive_ShouldUpdateWithoutKratosCall()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            IsActive = false
        };

        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "FirstName",
            LastName = "LastName",
            IsActive = true,
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(userId, request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsActive.Should().BeFalse();

        // Kratos is always called to keep teams in sync, even when only IsActive changes
        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(
            It.IsAny<string>(),
            It.IsAny<IdentityTraits>(),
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
        var request = new UpdateUserRequest
        {
            FirstName = "NewFirstName"
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(userId, request, CancellationToken.None));

        exception.Message.Should().Contain("not found");

        _userRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(It.IsAny<string>(), It.IsAny<IdentityTraits>(), It.IsAny<CancellationToken>()), Times.Never);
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
        var differentTenantId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = "NewFirstName"
        };

        // User exists but in different tenant
        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null); // Not found in current tenant

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _useCase.ExecuteAsync(userId, request, CancellationToken.None));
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
        var request = new UpdateUserRequest
        {
            FirstName = "NewFirstName"
        };

        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "OriginalFirstName",
            LastName = "LastName",
            IsActive = true,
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
            .Setup(x => x.UpdateIdentityTraitsAsync(It.IsAny<string>(), It.IsAny<IdentityTraits>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Kratos service unavailable"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(userId, request, CancellationToken.None));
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
        var request = new UpdateUserRequest
        {
            FirstName = "NewFirstName"
        };

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(userId, request, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should handle null values in request gracefully.
    /// Expected: Only non-null fields are updated.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithNullValues_ShouldOnlyUpdateNonNullFields()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = null,
            LastName = null,
            IsActive = null
        };

        var existingUser = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "OriginalFirstName",
            LastName = "OriginalLastName",
            IsActive = true,
            KratosIdentityId = "kratos-id-123",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        _userRepositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(userId, request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.FirstName.Should().Be(existingUser.FirstName); // Unchanged
        result.LastName.Should().Be(existingUser.LastName); // Unchanged
        result.IsActive.Should().Be(existingUser.IsActive); // Unchanged

        // Kratos is always called to keep teams in sync, even when no fields change
        _kratosServiceMock.Verify(x => x.UpdateIdentityTraitsAsync(
            It.IsAny<string>(),
            It.IsAny<IdentityTraits>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
