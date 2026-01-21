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
/// Unit tests for RolesController.
/// Tests all HTTP endpoints including validation, error handling, and response codes.
/// </summary>
public class RolesControllerTests
{
    private readonly Mock<ICreateRoleUseCase> _createRoleUseCaseMock;
    private readonly Mock<IListRolesUseCase> _listRolesUseCaseMock;
    private readonly Mock<IAssignRoleUseCase> _assignRoleUseCaseMock;
    private readonly Mock<IValidator<CreateRoleRequest>> _createValidatorMock;
    private readonly Mock<IValidator<AssignRoleRequest>> _assignValidatorMock;
    private readonly Mock<ILogger<RolesController>> _loggerMock;
    private readonly RolesController _controller;

    public RolesControllerTests()
    {
        _createRoleUseCaseMock = new Mock<ICreateRoleUseCase>();
        _listRolesUseCaseMock = new Mock<IListRolesUseCase>();
        _assignRoleUseCaseMock = new Mock<IAssignRoleUseCase>();
        _createValidatorMock = new Mock<IValidator<CreateRoleRequest>>();
        _assignValidatorMock = new Mock<IValidator<AssignRoleRequest>>();
        _loggerMock = new Mock<ILogger<RolesController>>();

        _controller = new RolesController(
            _createRoleUseCaseMock.Object,
            _listRolesUseCaseMock.Object,
            _assignRoleUseCaseMock.Object,
            _createValidatorMock.Object,
            _assignValidatorMock.Object,
            _loggerMock.Object);
    }

    #region CreateRole Tests

    /// <summary>
    /// Test: Should return 201 Created when role is created successfully.
    /// Expected: CreatedAtAction result with role DTO.
    /// </summary>
    [Fact]
    public async Task CreateRole_WithValidRequest_ShouldReturn201Created()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "Test Role",
            Description = "Test Description"
        };

        var roleDto = new RoleDto
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            IsSystemRole = false,
            IsActive = true,
            Permissions = new List<PermissionDto>()
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _createValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _createRoleUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roleDto);

        // Act
        var result = await _controller.CreateRole(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdAtResult = result as CreatedAtActionResult;
        createdAtResult!.StatusCode.Should().Be(201);
        createdAtResult.Value.Should().BeEquivalentTo(roleDto);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse containing validation errors.
    /// </summary>
    [Fact]
    public async Task CreateRole_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new CreateRoleRequest
        {
            Name = "" // Invalid: empty name
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Name", "Name is required"));

        _createValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.CreateRole(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().BeOfType<ErrorResponse>();
    }

    #endregion

    #region ListRoles Tests

    /// <summary>
    /// Test: Should return 200 OK with paged roles.
    /// Expected: Ok result with PagedResponse containing roles.
    /// </summary>
    [Fact]
    public async Task ListRoles_WithValidPagination_ShouldReturn200OK()
    {
        // Arrange
        var page = 1;
        var pageSize = 10;
        var pagedResponse = new PagedResponse<RoleDto>
        {
            Items = new List<RoleDto>
            {
                new RoleDto { Id = Guid.NewGuid(), Name = "Role1", IsActive = true },
                new RoleDto { Id = Guid.NewGuid(), Name = "Role2", IsActive = true }
            },
            TotalCount = 2,
            Page = page,
            PageSize = pageSize
        };

        _listRolesUseCaseMock
            .Setup(x => x.ExecuteAsync(page, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResponse);

        // Act
        var result = await _controller.ListRoles(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(pagedResponse);
    }

    #endregion

    #region AssignRole Tests

    /// <summary>
    /// Test: Should return 204 NoContent when role is assigned successfully to user.
    /// Expected: NoContent result.
    /// </summary>
    [Fact]
    public async Task AssignRole_WithValidUserAssignment_ShouldReturn204NoContent()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            TeamId = null
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _assignValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _assignRoleUseCaseMock
            .Setup(x => x.ExecuteAsync(request.RoleId, request.UserId, request.TeamId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.AssignRole(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        var noContentResult = result as NoContentResult;
        noContentResult!.StatusCode.Should().Be(204);
    }

    /// <summary>
    /// Test: Should return 204 NoContent when role is assigned successfully to team.
    /// Expected: NoContent result.
    /// </summary>
    [Fact]
    public async Task AssignRole_WithValidTeamAssignment_ShouldReturn204NoContent()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = null,
            TeamId = Guid.NewGuid()
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _assignValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _assignRoleUseCaseMock
            .Setup(x => x.ExecuteAsync(request.RoleId, request.UserId, request.TeamId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.AssignRole(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse.
    /// </summary>
    [Fact]
    public async Task AssignRole_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.Empty // Invalid: empty GUID
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("RoleId", "RoleId is required"));

        _assignValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.AssignRole(request, CancellationToken.None);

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
    public async Task AssignRole_WhenUseCaseThrowsException_ShouldPropagateException()
    {
        // Arrange
        var request = new AssignRoleRequest
        {
            RoleId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            TeamId = null
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _assignValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _assignRoleUseCaseMock
            .Setup(x => x.ExecuteAsync(request.RoleId, request.UserId, request.TeamId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Role not found"));

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _controller.AssignRole(request, CancellationToken.None));
    }

    #endregion
}
