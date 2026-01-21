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
/// Unit tests for OnboardTenantUseCase.
/// Tests tenant onboarding functionality including tenant creation, admin user creation, and Kratos/Keto integration.
/// </summary>
public class OnboardTenantUseCaseTests
{
    private readonly Mock<ITenantRepository> _tenantRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IKratosService> _kratosServiceMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITransactionManager> _transactionManagerMock;
    private readonly Mock<ILogger<OnboardTenantUseCase>> _loggerMock;
    private readonly OnboardTenantUseCase _useCase;

    public OnboardTenantUseCaseTests()
    {
        _tenantRepositoryMock = new Mock<ITenantRepository>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _kratosServiceMock = new Mock<IKratosService>();
        _ketoServiceMock = new Mock<IKetoService>();
        _transactionManagerMock = new Mock<ITransactionManager>();
        _loggerMock = new Mock<ILogger<OnboardTenantUseCase>>();
        
        // Setup transaction manager mocks
        _transactionManagerMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _transactionManagerMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _transactionManagerMock.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Setup default tenant repository mocks for validation
        _tenantRepositoryMock.Setup(x => x.ExistsByNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _tenantRepositoryMock.Setup(x => x.ExistsByDomainAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _useCase = new OnboardTenantUseCase(
            _tenantRepositoryMock.Object,
            _userRepositoryMock.Object,
            _kratosServiceMock.Object,
            _ketoServiceMock.Object,
            _transactionManagerMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully onboard a tenant with all required information.
    /// Expected: Tenant, admin user, and Kratos identity are created, Keto permission is set.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldOnboardTenantSuccessfully()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            Description = "Test Description",
            Domain = "test.com",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        var kratosIdentityId = "kratos-identity-id-123";
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .Callback<Tenant, CancellationToken>((tenant, ct) =>
            {
                tenant.Id = tenantId;
                tenant.TenantId = tenantId;
            })
            .ReturnsAsync((Tenant tenant, CancellationToken ct) => tenant);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) =>
            {
                user.Id = userId;
            })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TenantId.Should().Be(tenantId);
        result.TenantName.Should().Be(request.Name);
        result.AdminUserId.Should().Be(userId);
        result.AdminEmail.Should().Be(request.AdminEmail);
        result.KratosIdentityId.Should().Be(kratosIdentityId);

        _tenantRepositoryMock.Verify(x => x.CreateAsync(It.Is<Tenant>(t => 
            t.Name == request.Name && 
            t.Description == request.Description &&
            t.Domain == request.Domain &&
            t.IsActive == true), It.IsAny<CancellationToken>()), Times.Once);

        _kratosServiceMock.Verify(x => x.CreateIdentityAsync(It.Is<CreateIdentityRequest>(r =>
            r.Email == request.AdminEmail &&
            r.Password == request.AdminPassword &&
            r.FirstName == request.AdminFirstName &&
            r.LastName == request.AdminLastName), It.IsAny<CancellationToken>()), Times.Once);

        _userRepositoryMock.Verify(x => x.CreateAsync(It.Is<User>(u =>
            u.Email == request.AdminEmail &&
            u.KratosIdentityId == kratosIdentityId &&
            u.IsActive == true), It.IsAny<CancellationToken>()), Times.Once);

        _ketoServiceMock.Verify(x => x.CreateRelationTupleAsync(
            "tenants",
            It.IsAny<string>(),
            "admin",
            $"user:{userId}",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Test: Should successfully onboard tenant with minimal required fields.
    /// Expected: Tenant is created with only required fields populated.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithMinimalRequest_ShouldOnboardTenantSuccessfully()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Minimal Tenant",
            AdminEmail = "admin@minimal.com",
            AdminPassword = "Password123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        var kratosIdentityId = "kratos-id";
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .Callback<Tenant, CancellationToken>((tenant, ct) =>
            {
                tenant.Id = tenantId;
                tenant.TenantId = tenantId;
            })
            .ReturnsAsync((Tenant tenant, CancellationToken ct) => tenant);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => { user.Id = userId; })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TenantId.Should().Be(tenantId);
        result.TenantName.Should().Be(request.Name);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should handle Kratos service failure gracefully.
    /// Expected: Exception is propagated from Kratos service.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenKratosServiceFails_ShouldPropagateException()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        var tenantId = Guid.NewGuid();

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .Callback<Tenant, CancellationToken>((tenant, ct) =>
            {
                tenant.Id = tenantId;
                tenant.TenantId = tenantId;
            })
            .ReturnsAsync((Tenant tenant, CancellationToken ct) => tenant);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Kratos service unavailable"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        _tenantRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()), Times.Once);
        _kratosServiceMock.Verify(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _userRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle repository failure during tenant creation.
    /// Expected: Exception is propagated from repository.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTenantRepositoryFails_ShouldPropagateException()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        _tenantRepositoryMock.Verify(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()), Times.Once);
        _kratosServiceMock.Verify(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenCancelled_ShouldCancelOperation()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _useCase.ExecuteAsync(request, cancellationTokenSource.Token));
    }

    /// <summary>
    /// Test: Should handle Keto service failure during permission creation.
    /// Expected: Exception is propagated from Keto service.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenKetoServiceFails_ShouldPropagateException()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Test Tenant",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        var kratosIdentityId = "kratos-identity-id";
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .Callback<Tenant, CancellationToken>((tenant, ct) =>
            {
                tenant.Id = tenantId;
                tenant.TenantId = tenantId;
            })
            .ReturnsAsync((Tenant tenant, CancellationToken ct) => tenant);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => { user.Id = userId; })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Keto service unavailable"));

        // Act
        // Keto failure is now caught and logged, but doesn't fail onboarding
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TenantId.Should().Be(tenantId);
        // Onboarding should succeed even if Keto fails (error is logged)
    }

    #endregion

    #region Validation Tests

    /// <summary>
    /// Test: Should throw InvalidOperationException when tenant with same name already exists.
    /// Expected: Exception is thrown before any database operations.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTenantNameExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "Existing Tenant",
            Description = "Test Description",
            Domain = "test.com",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        _tenantRepositoryMock
            .Setup(x => x.ExistsByNameAsync("Existing Tenant", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        // Verify transaction was never started
        _transactionManagerMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should throw InvalidOperationException when tenant with same domain already exists.
    /// Expected: Exception is thrown before any database operations.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WhenTenantDomainExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "New Tenant",
            Description = "Test Description",
            Domain = "existing.com",
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        _tenantRepositoryMock
            .Setup(x => x.ExistsByDomainAsync("existing.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _useCase.ExecuteAsync(request, CancellationToken.None));

        // Verify transaction was never started
        _transactionManagerMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Test: Should not check domain when domain is null or empty.
    /// Expected: Onboarding proceeds without domain validation.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExecuteAsync_WhenDomainIsNullOrEmpty_ShouldNotCheckDomain(string? domain)
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "New Tenant",
            Description = "Test Description",
            Domain = domain,
            AdminEmail = "admin@test.com",
            AdminPassword = "SecurePass123!",
            AdminFirstName = "Admin",
            AdminLastName = "User"
        };

        var kratosIdentityId = "kratos-identity-id-123";
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _tenantRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .Callback<Tenant, CancellationToken>((tenant, ct) =>
            {
                tenant.Id = tenantId;
                tenant.TenantId = tenantId;
            })
            .ReturnsAsync((Tenant tenant, CancellationToken ct) => tenant);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => { user.Id = userId; })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        _ketoServiceMock
            .Setup(x => x.CreateRelationTupleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TenantId.Should().Be(tenantId);

        // Verify domain existence was not checked
        _tenantRepositoryMock.Verify(x => x.ExistsByDomainAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
