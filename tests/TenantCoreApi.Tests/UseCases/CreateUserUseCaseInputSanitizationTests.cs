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
/// Tests for input sanitization in CreateUserUseCase.
/// Verifies that XSS attempts are sanitized before storing in database.
/// </summary>
public class CreateUserUseCaseInputSanitizationTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IKratosService> _kratosServiceMock;
    private readonly Mock<IKetoService> _ketoServiceMock;
    private readonly Mock<ITenantContext> _tenantContextMock;
    private readonly Mock<ILogger<CreateUserUseCase>> _loggerMock;
    private readonly CreateUserUseCase _useCase;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly string _userId = "current-user-id";

    public CreateUserUseCaseInputSanitizationTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _kratosServiceMock = new Mock<IKratosService>();
        _ketoServiceMock = new Mock<IKetoService>();
        _tenantContextMock = new Mock<ITenantContext>();
        _loggerMock = new Mock<ILogger<CreateUserUseCase>>();

        _tenantContextMock.Setup(x => x.TenantId).Returns(_tenantId);
        _tenantContextMock.Setup(x => x.UserId).Returns(_userId);
        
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

    /// <summary>
    /// Test: Should sanitize HTML tags from FirstName before storing.
    /// Expected: HTML tags are removed from FirstName.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithHtmlTagsInFirstName_ShouldSanitizeInput()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            FirstName = "<script>alert('XSS')</script>John",
            LastName = "Doe"
        };

        var kratosIdentityId = "kratos-identity-id";
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => 
            { 
                user.Id = userId;
                capturedUser = user;
            })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        // Act
        await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.FirstName.Should().NotContain("<script>");
        capturedUser.FirstName.Should().NotContain("</script>");
        // The sanitized value should contain "John" but not the script tags
        // Note: "alert" may still be present as text after HTML encoding, which is safe
        capturedUser.FirstName.Should().Contain("John");
    }

    /// <summary>
    /// Test: Should sanitize HTML tags from LastName before storing.
    /// Expected: HTML tags are removed from LastName.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithHtmlTagsInLastName_ShouldSanitizeInput()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe<img src=x onerror=alert(1)>"
        };

        var kratosIdentityId = "kratos-identity-id";
        var userId = Guid.NewGuid();

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(request.Email, _tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _kratosServiceMock
            .Setup(x => x.CreateIdentityAsync(It.IsAny<CreateIdentityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(kratosIdentityId);

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => 
            { 
                user.Id = userId;
                capturedUser = user;
            })
            .ReturnsAsync((User user, CancellationToken ct) => user);

        // Act
        await _useCase.ExecuteAsync(request, CancellationToken.None);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.LastName.Should().NotContain("<img");
        capturedUser.LastName.Should().NotContain("onerror");
        capturedUser.LastName.Should().Contain("Doe");
    }
}
