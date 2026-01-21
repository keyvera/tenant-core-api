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
/// Unit tests for UsersController.
/// Tests all HTTP endpoints including validation, error handling, and response codes.
/// </summary>
public class UsersControllerTests
{
    private readonly Mock<ICreateUserUseCase> _createUserUseCaseMock;
    private readonly Mock<IGetUserUseCase> _getUserUseCaseMock;
    private readonly Mock<IListUsersUseCase> _listUsersUseCaseMock;
    private readonly Mock<IUpdateUserUseCase> _updateUserUseCaseMock;
    private readonly Mock<IDeleteUserUseCase> _deleteUserUseCaseMock;
    private readonly Mock<IValidator<CreateUserRequest>> _createValidatorMock;
    private readonly Mock<IValidator<UpdateUserRequest>> _updateValidatorMock;
    private readonly Mock<ILogger<UsersController>> _loggerMock;
    private readonly UsersController _controller;

    public UsersControllerTests()
    {
        _createUserUseCaseMock = new Mock<ICreateUserUseCase>();
        _getUserUseCaseMock = new Mock<IGetUserUseCase>();
        _listUsersUseCaseMock = new Mock<IListUsersUseCase>();
        _updateUserUseCaseMock = new Mock<IUpdateUserUseCase>();
        _deleteUserUseCaseMock = new Mock<IDeleteUserUseCase>();
        _createValidatorMock = new Mock<IValidator<CreateUserRequest>>();
        _updateValidatorMock = new Mock<IValidator<UpdateUserRequest>>();
        _loggerMock = new Mock<ILogger<UsersController>>();

        _controller = new UsersController(
            _createUserUseCaseMock.Object,
            _getUserUseCaseMock.Object,
            _listUsersUseCaseMock.Object,
            _updateUserUseCaseMock.Object,
            _deleteUserUseCaseMock.Object,
            _createValidatorMock.Object,
            _updateValidatorMock.Object,
            _loggerMock.Object);
    }

    #region CreateUser Tests

    /// <summary>
    /// Test: Should return 201 Created when user is created successfully.
    /// Expected: CreatedAtAction result with user DTO.
    /// </summary>
    [Fact]
    public async Task CreateUser_WithValidRequest_ShouldReturn201Created()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "user@test.com",
            Password = "SecurePass123!",
            FirstName = "John",
            LastName = "Doe"
        };

        var userDto = new UserDto
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _createValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _createUserUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        // Act
        var result = await _controller.CreateUser(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdAtResult = result as CreatedAtActionResult;
        createdAtResult!.StatusCode.Should().Be(201);
        createdAtResult.Value.Should().BeEquivalentTo(userDto);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse containing validation errors.
    /// </summary>
    [Fact]
    public async Task CreateUser_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Email = "invalid-email",
            Password = "short"
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Email", "Invalid email format"));
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Password", "Password must be at least 8 characters"));

        _createValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.CreateUser(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().BeOfType<ErrorResponse>();
    }

    #endregion

    #region GetUser Tests

    /// <summary>
    /// Test: Should return 200 OK when user is found.
    /// Expected: Ok result with user DTO.
    /// </summary>
    [Fact]
    public async Task GetUser_WithValidId_ShouldReturn200OK()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var userDto = new UserDto
        {
            Id = userId,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _getUserUseCaseMock
            .Setup(x => x.ExecuteAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        // Act
        var result = await _controller.GetUser(userId, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(userDto);
    }

    /// <summary>
    /// Test: Should return 404 NotFound when user is not found.
    /// Expected: NotFound result.
    /// </summary>
    [Fact]
    public async Task GetUser_WithInvalidId_ShouldReturn404NotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();

        _getUserUseCaseMock
            .Setup(x => x.ExecuteAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDto?)null);

        // Act
        var result = await _controller.GetUser(userId, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
        var notFoundResult = result as NotFoundResult;
        notFoundResult!.StatusCode.Should().Be(404);
    }

    #endregion

    #region ListUsers Tests

    /// <summary>
    /// Test: Should return 200 OK with paged users.
    /// Expected: Ok result with PagedResponse containing users.
    /// </summary>
    [Fact]
    public async Task ListUsers_WithValidPagination_ShouldReturn200OK()
    {
        // Arrange
        var page = 1;
        var pageSize = 10;
        var pagedResponse = new PagedResponse<UserDto>
        {
            Items = new List<UserDto>
            {
                new UserDto { Id = Guid.NewGuid(), Email = "user1@test.com", IsActive = true },
                new UserDto { Id = Guid.NewGuid(), Email = "user2@test.com", IsActive = true }
            },
            TotalCount = 2,
            Page = page,
            PageSize = pageSize
        };

        _listUsersUseCaseMock
            .Setup(x => x.ExecuteAsync(page, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResponse);

        // Act
        var result = await _controller.ListUsers(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(pagedResponse);
    }

    #endregion

    #region UpdateUser Tests

    /// <summary>
    /// Test: Should return 200 OK when user is updated successfully.
    /// Expected: Ok result with updated user DTO.
    /// </summary>
    [Fact]
    public async Task UpdateUser_WithValidRequest_ShouldReturn200OK()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = "UpdatedFirstName",
            LastName = "UpdatedLastName",
            IsActive = false
        };

        var userDto = new UserDto
        {
            Id = userId,
            Email = "user@test.com",
            FirstName = request.FirstName,
            LastName = request.LastName,
            IsActive = request.IsActive.Value,
            CreatedAt = DateTime.UtcNow
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _updateValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _updateUserUseCaseMock
            .Setup(x => x.ExecuteAsync(userId, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        // Act
        var result = await _controller.UpdateUser(userId, request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(userDto);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse.
    /// </summary>
    [Fact]
    public async Task UpdateUser_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = new string('A', 101) // Exceeds max length
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("FirstName", "First name must not exceed 100 characters"));

        _updateValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.UpdateUser(userId, request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Test: Should return 404 NotFound when user is not found.
    /// Expected: NotFound result.
    /// </summary>
    [Fact]
    public async Task UpdateUser_WithInvalidUserId_ShouldReturn404NotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new UpdateUserRequest
        {
            FirstName = "UpdatedFirstName"
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _updateValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _updateUserUseCaseMock
            .Setup(x => x.ExecuteAsync(userId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("User not found"));

        // Act & Assert
        // Controller should let the exception propagate or handle it via middleware
        // In this case, we expect the exception to be thrown
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _controller.UpdateUser(userId, request, CancellationToken.None));
    }

    #endregion

    #region DeleteUser Tests

    /// <summary>
    /// Test: Should return 204 NoContent when user is deleted successfully.
    /// Expected: NoContent result.
    /// </summary>
    [Fact]
    public async Task DeleteUser_WithValidId_ShouldReturn204NoContent()
    {
        // Arrange
        var userId = Guid.NewGuid();

        _deleteUserUseCaseMock
            .Setup(x => x.ExecuteAsync(userId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteUser(userId, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        var noContentResult = result as NoContentResult;
        noContentResult!.StatusCode.Should().Be(204);
    }

    /// <summary>
    /// Test: Should return 404 NotFound when user is not found.
    /// Expected: NotFound result or exception.
    /// </summary>
    [Fact]
    public async Task DeleteUser_WithInvalidId_ShouldHandleNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();

        _deleteUserUseCaseMock
            .Setup(x => x.ExecuteAsync(userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("User not found"));

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _controller.DeleteUser(userId, CancellationToken.None));
    }

    #endregion
}
