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
/// Unit tests for GetUserUseCase.
/// Tests user retrieval functionality including tenant isolation and null handling.
/// </summary>
public class GetUserUseCaseTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<GetUserUseCase>> _loggerMock;
    private readonly GetUserUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public GetUserUseCaseTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<GetUserUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new GetUserUseCase(
            _userRepositoryMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully retrieve user by ID.
    /// Expected: UserDto is returned with all user properties mapped correctly.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidUserId_ShouldReturnUserDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(userId);
        result.Email.Should().Be(user.Email);
        result.FirstName.Should().Be(user.FirstName);
        result.LastName.Should().Be(user.LastName);
        result.IsActive.Should().Be(user.IsActive);
        result.CreatedAt.Should().Be(user.CreatedAt);

        _userRepositoryMock.Verify(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully retrieve inactive user.
    /// Expected: UserDto is returned with IsActive=false.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithInactiveUser_ShouldReturnUserDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "inactive@test.com",
            FirstName = "Inactive",
            LastName = "User",
            IsActive = false,
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.IsActive.Should().BeFalse();
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should return null when user is not found.
    /// Expected: Null is returned instead of throwing exception.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserNotFound_ShouldReturnNull()
    {
        // Arrange
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        result.Should().BeNull();
        _userRepositoryMock.Verify(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - user from different tenant should not be found.
    /// Expected: Null is returned when user belongs to different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserInDifferentTenant_ShouldReturnNull()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // User exists but in different tenant - repository returns null for current tenant
        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        result.Should().BeNull();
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
    /// Test: Should handle user with null optional fields gracefully.
    /// Expected: UserDto is returned with null optional fields.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithNullOptionalFields_ShouldReturnUserDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            TenantId = _tenantId,
            Email = "user@test.com",
            FirstName = null,
            LastName = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _useCase.ExecuteAsync(userId, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.FirstName.Should().BeNull();
        result.LastName.Should().BeNull();
    }

    #endregion
}
