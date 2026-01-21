using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Api.Controllers;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.UseCases;
using Xunit;

namespace TenantCoreApi.Tests.Controllers;

/// <summary>
/// Unit tests for TenantsController.
/// Tests tenant onboarding endpoint including validation and error handling.
/// </summary>
public class TenantsControllerTests
{
    private readonly Mock<IOnboardTenantUseCase> _onboardTenantUseCaseMock;
    private readonly Mock<IValidator<OnboardTenantRequest>> _validatorMock;
    private readonly Mock<IValidateTenantDomainUseCase> _validateTenantDomainUseCaseMock;
    private readonly Mock<IValidator<ValidateTenantDomainRequest>> _validateDomainValidatorMock;
    private readonly Mock<ILogger<TenantsController>> _loggerMock;
    private readonly TenantsController _controller;

    public TenantsControllerTests()
    {
        _onboardTenantUseCaseMock = new Mock<IOnboardTenantUseCase>();
        _validatorMock = new Mock<IValidator<OnboardTenantRequest>>();
        _validateTenantDomainUseCaseMock = new Mock<IValidateTenantDomainUseCase>();
        _validateDomainValidatorMock = new Mock<IValidator<ValidateTenantDomainRequest>>();
        _loggerMock = new Mock<ILogger<TenantsController>>();

        _controller = new TenantsController(
            _onboardTenantUseCaseMock.Object,
            _validatorMock.Object,
            _validateTenantDomainUseCaseMock.Object,
            _validateDomainValidatorMock.Object,
            _loggerMock.Object);
    }

    #region OnboardTenant Tests

    /// <summary>
    /// Test: Should return 201 Created when tenant is onboarded successfully.
    /// Expected: CreatedAtAction result with OnboardTenantResponse.
    /// </summary>
    [Fact]
    public async Task OnboardTenant_WithValidRequest_ShouldReturn201Created()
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

        var response = new OnboardTenantResponse
        {
            TenantId = Guid.NewGuid(),
            TenantName = request.Name,
            AdminUserId = Guid.NewGuid(),
            AdminEmail = request.AdminEmail,
            KratosIdentityId = "kratos-id-123"
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _validatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _onboardTenantUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.OnboardTenant(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdAtResult = result as CreatedAtActionResult;
        createdAtResult!.StatusCode.Should().Be(201);
        createdAtResult.Value.Should().BeEquivalentTo(response);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse containing validation errors.
    /// </summary>
    [Fact]
    public async Task OnboardTenant_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new OnboardTenantRequest
        {
            Name = "", // Invalid: empty name
            AdminEmail = "invalid-email", // Invalid: not a valid email
            AdminPassword = "short" // Invalid: too short
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Name", "Name is required"));
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("AdminEmail", "Invalid email format"));
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("AdminPassword", "Password must be at least 8 characters"));

        _validatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.OnboardTenant(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().BeOfType<ErrorResponse>();
    }

    /// <summary>
    /// Test: Should handle exceptions from use case gracefully.
    /// Expected: Exception is propagated (handled by middleware).
    /// </summary>
    [Fact]
    public async Task OnboardTenant_WhenUseCaseThrowsException_ShouldPropagateException()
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

        var validationResult = new FluentValidation.Results.ValidationResult();
        _validatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _onboardTenantUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database connection failed"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _controller.OnboardTenant(request, CancellationToken.None));
    }

    /// <summary>
    /// Test: Should handle cancellation token properly.
    /// Expected: Operation is cancelled when cancellation token is triggered.
    /// </summary>
    [Fact]
    public async Task OnboardTenant_WhenCancelled_ShouldCancelOperation()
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

        _validatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => 
            _controller.OnboardTenant(request, cancellationTokenSource.Token));
    }

    #endregion

    #region ValidateTenantDomain Tests

    /// <summary>
    /// Test: Should return 200 OK when domain is valid and tenant is active.
    /// Expected: Ok result with ValidateTenantDomainResponse indicating valid domain.
    /// </summary>
    [Fact]
    public async Task ValidateTenantDomain_WithValidActiveTenant_ShouldReturn200Ok()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest
        {
            Domain = "example.com"
        };

        var tenantId = Guid.NewGuid();
        var tenantDto = new TenantDto
        {
            Id = tenantId,
            Name = "Example Tenant",
            Domain = "example.com",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var response = new ValidateTenantDomainResponse
        {
            IsValid = true,
            Tenant = tenantDto,
            ErrorMessage = null
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _validateDomainValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _validateTenantDomainUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.ValidateTenantDomain(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(response);
    }

    /// <summary>
    /// Test: Should return 200 OK when domain is invalid (tenant not found).
    /// Expected: Ok result with ValidateTenantDomainResponse indicating invalid domain.
    /// </summary>
    [Fact]
    public async Task ValidateTenantDomain_WithNonExistentDomain_ShouldReturn200OkWithInvalidResponse()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest
        {
            Domain = "nonexistent.com"
        };

        var response = new ValidateTenantDomainResponse
        {
            IsValid = false,
            Tenant = null,
            ErrorMessage = "Tenant not found for the provided domain"
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _validateDomainValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _validateTenantDomainUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.ValidateTenantDomain(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(response);
        var responseValue = okResult.Value as ValidateTenantDomainResponse;
        responseValue!.IsValid.Should().BeFalse();
    }

    /// <summary>
    /// Test: Should return 200 OK when tenant exists but is inactive.
    /// Expected: Ok result with ValidateTenantDomainResponse indicating invalid domain.
    /// </summary>
    [Fact]
    public async Task ValidateTenantDomain_WithInactiveTenant_ShouldReturn200OkWithInvalidResponse()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest
        {
            Domain = "inactive.com"
        };

        var response = new ValidateTenantDomainResponse
        {
            IsValid = false,
            Tenant = null,
            ErrorMessage = "Tenant account is not active"
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _validateDomainValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _validateTenantDomainUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.ValidateTenantDomain(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(response);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse containing validation errors.
    /// </summary>
    [Fact]
    public async Task ValidateTenantDomain_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest
        {
            Domain = "" // Invalid: empty domain
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Domain", "Domain is required"));

        _validateDomainValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.ValidateTenantDomain(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().BeOfType<ErrorResponse>();

        _validateTenantDomainUseCaseMock.Verify(
            x => x.ExecuteAsync(It.IsAny<ValidateTenantDomainRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when domain format is invalid.
    /// Expected: BadRequest result with ErrorResponse containing validation errors.
    /// </summary>
    [Fact]
    public async Task ValidateTenantDomain_WithInvalidDomainFormat_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest
        {
            Domain = "invalid..domain" // Invalid: double dots
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Domain", "Invalid domain format"));

        _validateDomainValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.ValidateTenantDomain(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
    }

    #endregion
}
