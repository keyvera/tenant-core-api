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
/// Unit tests for CreateUserUseCase.
/// Tests user creation functionality including validation, Kratos integration, and tenant isolation.
/// </summary>
public class CreateUserUseCaseTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IKratosService> _kratosServiceMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<CreateUserUseCase>> _loggerMock;
    private readonly CreateUserUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";
    private readonly string _userEmail = "current@user.com";

    public CreateUserUseCaseTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _kratosServiceMock = new Mock<IKratosService>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<CreateUserUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        _tenantContextMock.Setup(x => x.UserEmail).Returns(_userEmail);
        
        // Setup default authorization check to return true
        _ketoServiceMock.Setup(x => x.CheckPermissionAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _useCase = new CreateUserUseCase(
            _userRepositoryMock.Object,
            _kratosServiceMock.Object,
            _ketoServiceMock.Object,
            _tenantContextMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully create a user with all required information.
    /// Expected: User is created in database and Kratos identity is created.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldCreateUserSuccessfully()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "newuser@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
        };

        var kratosIdentityId = "kratos-identity-id-123";
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => { user.Id = userId; })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(userId);
        result.Email.Should().Be(request.Email);
        result.FirstName.Should().Be(request.FirstName);
        result.LastName.Should().Be(request.LastName);
        result.IsActive.Should().BeTrue();

        _userRepositoryMock.Verify(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()), Times.Once);
        _kratosServiceMock.Verify(x => x.CreateIdentityAsync(It.Is<CreateIdentityRequest>(r =>
            r.Email == request.Email &&
            r.Password == request.Password &&
            r.FirstName == request.FirstName &&
            r.LastName == request.LastName &&
            r.TenantId == _tenantId), It.IsAny<CancellationToken>()), Times.Once);
        _userRepositoryMock.Verify(x => x.CreateAsync(It.Is<User>(u =>
            u.Email == request.Email &&
            u.KratosIdentityId == kratosIdentityId &&
            u.TenantId == _tenantId &&
            u.IsActive == true), It.IsAny<CancellationToken>()), Times.Once);
        // Note: CreatedBy is set automatically by ApplicationDbContext.SaveChangesAsync
    }

    /// <summary>
    /// Test: Should successfully create a user with minimal required fields.
    /// Expected: User is created with only email and password.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithMinimalRequest_ShouldCreateUserSuccessfully()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "minimal@test.com",
            Password = "SecurePass123!"
        };

        var kratosIdentityId = "kratos-id";
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => { user.Id = userId; })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be(request.Email);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should throw exception when user with same email already exists.
    /// Expected: InvalidOperationException is thrown.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenUserAlreadyExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "existing@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
        };

        var existingUser = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            TenantId = _tenantId
        };

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        exception.Message.Should().Contain("already exists");

        _userRepositoryMock.Verify(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()), Times.Once);
        _kratosServiceMock.Verify(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _userRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle Kratos service failure gracefully.
    /// Expected: Exception is propagated from Kratos service.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenKratosServiceFails_ShouldPropagateException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "newuser@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
        };

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Kratos service unavailable"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        _userRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle repository failure during user creation.
    /// Expected: Exception is propagated from repository.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenRepositoryFails_ShouldPropagateException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "newuser@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
        };

        var kratosIdentityId = "kratos-id";

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "newuser@test.com",
            Password = "SecurePass123!"
        };

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(request, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should ensure tenant isolation - user from different tenant should not conflict.
    /// Expected: User is created successfully even if email exists in different tenant.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenEmailExistsInDifferentTenant_ShouldCreateUserSuccessfully()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
        };

        var differentTenantId = Guid.NewGuid();
        var existingUserDifferentTenant = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            TenantId = differentTenantId // Different tenant
        };

        var kratosIdentityId = "kratos-id";
        var userId = Guid.NewGuid();

        // Setup: GetByEmailAsync should return null for current tenant (email doesn't exist in this tenant)
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => { user.Id = userId; })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be(request.Email);
        _userRepositoryMock.Verify(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
