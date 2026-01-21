using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCoreApi.Application.DTOs;
using TenantCoreApi.Application.Interfaces.IRepositories;
using TenantCoreApi.Application.UseCases;
using TenantCoreApi.Domain.Entities;
using Xunit;

namespace TenantCoreApi.Tests.UseCases;

/// <summary>
/// Unit tests for ValidateTenantDomainUseCase.
/// Tests tenant domain validation functionality.
/// </summary>
public class ValidateTenantDomainUseCaseTests
{
    private readonly Mock<ITenantRepository> _tenantRepositoryMock;
    private readonly Mock<ILogger<ValidateTenantDomainUseCase>> _loggerMock;
    private readonly ValidateTenantDomainUseCase _useCase;

    public ValidateTenantDomainUseCaseTests()
    {
        _tenantRepositoryMock = new Mock<ITenantRepository>();
        _loggerMock = new Mock<ILogger<ValidateTenantDomainUseCase>>();
        
        _useCase = new ValidateTenantDomainUseCase(
            _tenantRepositoryMock.Object,
            _loggerMock.Object);
    }

    #region Success Scenarios

    /// <summary>
    /// Test: Should successfully validate an active tenant domain.
    /// Expected: Returns valid response with tenant information.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithValidActiveTenantDomain_ShouldReturnValidResponse()
    {
        // Arrange
        var domain = "example.com";
        var request = new ValidateTenantDomainRequest { Domain = domain };
        
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Example Tenant",
            Domain = domain,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _tenantRepositoryMock
            .Setup(x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.Tenant.Should().NotBeNull();
        result.Tenant!.Id.Should().Be(tenantId);
        result.Tenant.Domain.Should().Be(domain);
        result.Tenant.IsActive.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();

        _tenantRepositoryMock.Verify(
            x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Test: Should handle domain with different case.
    /// Expected: Normalizes domain to lowercase and returns valid response.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithMixedCaseDomain_ShouldNormalizeAndReturnValidResponse()
    {
        // Arrange
        var domain = "Example.COM";
        var normalizedDomain = domain.ToLowerInvariant();
        var request = new ValidateTenantDomainRequest { Domain = domain };
        
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Example Tenant",
            Domain = normalizedDomain,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _tenantRepositoryMock
            .Setup(x => x.GetByDomainAsync(normalizedDomain, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.Tenant.Should().NotBeNull();
        result.Tenant!.Domain.Should().Be(normalizedDomain);

        _tenantRepositoryMock.Verify(
            x => x.GetByDomainAsync(normalizedDomain, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Failure Scenarios

    /// <summary>
    /// Test: Should return invalid response when domain is empty.
    /// Expected: Returns invalid response with error message.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithEmptyDomain_ShouldReturnInvalidResponse()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest { Domain = string.Empty };

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.Tenant.Should().BeNull();
        result.ErrorMessage.Should().Be("Domain is required");

        _tenantRepositoryMock.Verify(
            x => x.GetByDomainAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Test: Should return invalid response when domain is whitespace.
    /// Expected: Returns invalid response with error message.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithWhitespaceDomain_ShouldReturnInvalidResponse()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest { Domain = "   " };

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.Tenant.Should().BeNull();
        result.ErrorMessage.Should().Be("Domain is required");
    }

    /// <summary>
    /// Test: Should return invalid response when tenant is not found.
    /// Expected: Returns invalid response with error message.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithNonExistentDomain_ShouldReturnInvalidResponse()
    {
        // Arrange
        var domain = "nonexistent.com";
        var request = new ValidateTenantDomainRequest { Domain = domain };

        _tenantRepositoryMock
            .Setup(x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tenant?)null);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.Tenant.Should().BeNull();
        result.ErrorMessage.Should().Be("Tenant not found for the provided domain");

        _tenantRepositoryMock.Verify(
            x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Test: Should return invalid response when tenant exists but is inactive.
    /// Expected: Returns invalid response with error message.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithInactiveTenant_ShouldReturnInvalidResponse()
    {
        // Arrange
        var domain = "inactive.com";
        var request = new ValidateTenantDomainRequest { Domain = domain };
        
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Inactive Tenant",
            Domain = domain,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };

        _tenantRepositoryMock
            .Setup(x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.Tenant.Should().BeNull();
        result.ErrorMessage.Should().Be("Tenant account is not active");

        _tenantRepositoryMock.Verify(
            x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Test: Should handle null domain.
    /// Expected: Returns invalid response with error message.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithNullDomain_ShouldReturnInvalidResponse()
    {
        // Arrange
        var request = new ValidateTenantDomainRequest { Domain = null! };

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.Tenant.Should().BeNull();
        result.ErrorMessage.Should().Be("Domain is required");
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Test: Should trim whitespace from domain.
    /// Expected: Trims domain and validates successfully.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_WithWhitespacePadding_ShouldTrimAndValidate()
    {
        // Arrange
        var domain = "example.com";
        var domainWithWhitespace = $"  {domain}  ";
        var request = new ValidateTenantDomainRequest { Domain = domainWithWhitespace };
        
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            TenantId = tenantId,
            Name = "Example Tenant",
            Domain = domain,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _tenantRepositoryMock
            .Setup(x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.Tenant.Should().NotBeNull();

        _tenantRepositoryMock.Verify(
            x => x.GetByDomainAsync(domain.ToLowerInvariant(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}
