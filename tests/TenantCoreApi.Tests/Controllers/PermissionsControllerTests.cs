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
/// Unit tests for PermissionsController.
/// Tests all HTTP endpoints including validation, error handling, and response codes.
/// </summary>
public class PermissionsControllerTests
{
    private readonly Mock<ICreatePermissionUseCase> _createPermissionUseCaseMock;
    private readonly Mock<IListPermissionsUseCase> _listPermissionsUseCaseMock;
    private readonly Mock<IValidator<CreatePermissionRequest>> _createValidatorMock;
    private readonly Mock<ILogger<PermissionsController>> _loggerMock;
    private readonly PermissionsController _controller;

    public PermissionsControllerTests()
    {
        _createPermissionUseCaseMock = new Mock<ICreatePermissionUseCase>();
        _listPermissionsUseCaseMock = new Mock<IListPermissionsUseCase>();
        _createValidatorMock = new Mock<IValidator<CreatePermissionRequest>>();
        _loggerMock = new Mock<ILogger<PermissionsController>>();
        
        // Setup validator to return valid by default
        // Individual tests can override this to return validation errors
        _createValidatorMock.Setup(x => x.ValidateAsync(
            It.IsAny<CreatePermissionRequest>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new FluentValidation.Results.ValidationResult());

        _controller = new PermissionsController(
            _createPermissionUseCaseMock.Object,
            _listPermissionsUseCaseMock.Object,
            _createValidatorMock.Object,
            _loggerMock.Object);
    }

    #region CreatePermission Tests

    /// <summary>
    /// Test: Should return 201 Created when permission is created successfully.
    /// Expected: CreatedAtAction result with permission DTO.
    /// </summary>
    [Fact]
    public async Task CreatePermission_WithValidRequest_ShouldReturn201Created()
    {
        // Arrange
        var request = new CreatePermissionRequest
        {
            Name = "test.permission",
            Resource = "test-resource",
            Action = "read",
            Description = "Test Description"
        };

        var permissionDto = new PermissionDto
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Resource = request.Resource,
            Action = request.Action,
            Description = request.Description
        };

        _createPermissionUseCaseMock
            .Setup(x => x.ExecuteAsync(request.Name, request.Resource, request.Action, request.Description, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permissionDto);

        // Act
        var result = await _controller.CreatePermission(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdAtResult = result as CreatedAtActionResult;
        createdAtResult!.StatusCode.Should().Be(201);
        createdAtResult.Value.Should().BeEquivalentTo(permissionDto);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when name is missing.
    /// Expected: BadRequest result with ErrorResponse.
    /// </summary>
    [Fact]
    public async Task CreatePermission_WithMissingName_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new CreatePermissionRequest
        {
            Name = "",
            Resource = "test-resource",
            Action = "read"
        };

        // Setup validator to return validation errors
        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Name", "Name is required"));
        _createValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.CreatePermission(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().BeOfType<ErrorResponse>();
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when resource is missing.
    /// Expected: BadRequest result with ErrorResponse.
    /// </summary>
    [Fact]
    public async Task CreatePermission_WithMissingResource_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new CreatePermissionRequest
        {
            Name = "test.permission",
            Resource = "",
            Action = "read"
        };

        // Setup validator to return validation errors
        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Resource", "Resource is required"));
        _createValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.CreatePermission(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when action is missing.
    /// Expected: BadRequest result with ErrorResponse.
    /// </summary>
    [Fact]
    public async Task CreatePermission_WithMissingAction_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new CreatePermissionRequest
        {
            Name = "test.permission",
            Resource = "test-resource",
            Action = ""
        };

        // Setup validator to return validation errors
        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Action", "Action is required"));
        _createValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.CreatePermission(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Test: Should handle exceptions from use case gracefully.
    /// Expected: Exception is propagated (handled by middleware).
    /// </summary>
    [Fact]
    public async Task CreatePermission_WhenUseCaseThrowsException_ShouldPropagateException()
    {
        // Arrange
        var request = new CreatePermissionRequest
        {
            Name = "test.permission",
            Resource = "test-resource",
            Action = "read"
        };

        _createPermissionUseCaseMock
            .Setup(x => x.ExecuteAsync(request.Name, request.Resource, request.Action, request.Description, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Permission already exists"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _controller.CreatePermission(request, CancellationToken.None));
    }

    #endregion

    #region ListPermissions Tests

    /// <summary>
    /// Test: Should return 200 OK with paged permissions.
    /// Expected: Ok result with PagedResponse containing permissions.
    /// </summary>
    [Fact]
    public async Task ListPermissions_WithValidPagination_ShouldReturn200OK()
    {
        // Arrange
        var page = 1;
        var pageSize = 10;
        var pagedResponse = new PagedResponse<PermissionDto>
        {
            Items = new List<PermissionDto>
            {
                new PermissionDto { Id = Guid.NewGuid(), Name = "permission1", Resource = "r1", Action = "a1" },
                new PermissionDto { Id = Guid.NewGuid(), Name = "permission2", Resource = "r2", Action = "a2" }
            },
            TotalCount = 2,
            Page = page,
            PageSize = pageSize
        };

        _listPermissionsUseCaseMock
            .Setup(x => x.ExecuteAsync(page, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResponse);

        // Act
        var result = await _controller.ListPermissions(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(pagedResponse);
    }

    #endregion
}
