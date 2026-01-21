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
/// Unit tests for TeamsController.
/// Tests all HTTP endpoints including validation, error handling, and response codes.
/// </summary>
public class TeamsControllerTests
{
    private readonly Mock<ICreateTeamUseCase> _createTeamUseCaseMock;
    private readonly Mock<IListTeamsUseCase> _listTeamsUseCaseMock;
    private readonly Mock<IAddTeamMemberUseCase> _addTeamMemberUseCaseMock;
    private readonly Mock<IRemoveTeamMemberUseCase> _removeTeamMemberUseCaseMock;
    private readonly Mock<IValidator<CreateTeamRequest>> _createValidatorMock;
    private readonly Mock<IValidator<AddTeamMemberRequest>> _addMemberValidatorMock;
    private readonly Mock<ILogger<TeamsController>> _loggerMock;
    private readonly TeamsController _controller;

    public TeamsControllerTests()
    {
        _createTeamUseCaseMock = new Mock<ICreateTeamUseCase>();
        _listTeamsUseCaseMock = new Mock<IListTeamsUseCase>();
        _addTeamMemberUseCaseMock = new Mock<IAddTeamMemberUseCase>();
        _removeTeamMemberUseCaseMock = new Mock<IRemoveTeamMemberUseCase>();
        _createValidatorMock = new Mock<IValidator<CreateTeamRequest>>();
        _addMemberValidatorMock = new Mock<IValidator<AddTeamMemberRequest>>();
        _loggerMock = new Mock<ILogger<TeamsController>>();

        _controller = new TeamsController(
            _createTeamUseCaseMock.Object,
            _listTeamsUseCaseMock.Object,
            _addTeamMemberUseCaseMock.Object,
            _removeTeamMemberUseCaseMock.Object,
            _createValidatorMock.Object,
            _addMemberValidatorMock.Object,
            _loggerMock.Object);
    }

    #region CreateTeam Tests

    /// <summary>
    /// Test: Should return 201 Created when team is created successfully.
    /// Expected: CreatedAtAction result with team DTO.
    /// </summary>
    [Fact]
    public async Task CreateTeam_WithValidRequest_ShouldReturn201Created()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "Test Team",
            Description = "Test Description"
        };

        var teamDto = new TeamDto
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _createValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _createTeamUseCaseMock
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(teamDto);

        // Act
        var result = await _controller.CreateTeam(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdAtResult = result as CreatedAtActionResult;
        createdAtResult!.StatusCode.Should().Be(201);
        createdAtResult.Value.Should().BeEquivalentTo(teamDto);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse containing validation errors.
    /// </summary>
    [Fact]
    public async Task CreateTeam_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new CreateTeamRequest
        {
            Name = "" // Invalid: empty name
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("Name", "Name is required"));

        _createValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.CreateTeam(request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().BeOfType<ErrorResponse>();
    }

    #endregion

    #region ListTeams Tests

    /// <summary>
    /// Test: Should return 200 OK with paged teams.
    /// Expected: Ok result with PagedResponse containing teams.
    /// </summary>
    [Fact]
    public async Task ListTeams_WithValidPagination_ShouldReturn200OK()
    {
        // Arrange
        var page = 1;
        var pageSize = 10;
        var pagedResponse = new PagedResponse<TeamDto>
        {
            Items = new List<TeamDto>
            {
                new TeamDto { Id = Guid.NewGuid(), Name = "Team1", IsActive = true },
                new TeamDto { Id = Guid.NewGuid(), Name = "Team2", IsActive = true }
            },
            TotalCount = 2,
            Page = page,
            PageSize = pageSize
        };

        _listTeamsUseCaseMock
            .Setup(x => x.ExecuteAsync(page, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResponse);

        // Act
        var result = await _controller.ListTeams(page, pageSize, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(pagedResponse);
    }

    #endregion

    #region AddTeamMember Tests

    /// <summary>
    /// Test: Should return 204 NoContent when team member is added successfully.
    /// Expected: NoContent result.
    /// </summary>
    [Fact]
    public async Task AddTeamMember_WithValidRequest_ShouldReturn204NoContent()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var request = new AddTeamMemberRequest
        {
            UserId = Guid.NewGuid()
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _addMemberValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _addTeamMemberUseCaseMock
            .Setup(x => x.ExecuteAsync(teamId, request.UserId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.AddTeamMember(teamId, request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        var noContentResult = result as NoContentResult;
        noContentResult!.StatusCode.Should().Be(204);
    }

    /// <summary>
    /// Test: Should return 400 BadRequest when validation fails.
    /// Expected: BadRequest result with ErrorResponse.
    /// </summary>
    [Fact]
    public async Task AddTeamMember_WithInvalidRequest_ShouldReturn400BadRequest()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var request = new AddTeamMemberRequest
        {
            UserId = Guid.Empty // Invalid: empty GUID
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        validationResult.Errors.Add(new FluentValidation.Results.ValidationFailure("UserId", "UserId is required"));

        _addMemberValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        // Act
        var result = await _controller.AddTeamMember(teamId, request, CancellationToken.None);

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
    public async Task AddTeamMember_WhenUseCaseThrowsException_ShouldPropagateException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var request = new AddTeamMemberRequest
        {
            UserId = Guid.NewGuid()
        };

        var validationResult = new FluentValidation.Results.ValidationResult();
        _addMemberValidatorMock
            .Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validationResult);

        _addTeamMemberUseCaseMock
            .Setup(x => x.ExecuteAsync(teamId, request.UserId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Team not found"));

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _controller.AddTeamMember(teamId, request, CancellationToken.None));
    }

    #endregion

    #region RemoveTeamMember Tests

    /// <summary>
    /// Test: Should return 204 NoContent when team member is removed successfully.
    /// Expected: NoContent result.
    /// </summary>
    [Fact]
    public async Task RemoveTeamMember_WithValidIds_ShouldReturn204NoContent()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _removeTeamMemberUseCaseMock
            .Setup(x => x.ExecuteAsync(teamId, userId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.RemoveTeamMember(teamId, userId, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        var noContentResult = result as NoContentResult;
        noContentResult!.StatusCode.Should().Be(204);
    }

    /// <summary>
    /// Test: Should handle exceptions from use case gracefully.
    /// Expected: Exception is propagated (handled by middleware).
    /// </summary>
    [Fact]
    public async Task RemoveTeamMember_WhenUseCaseThrowsException_ShouldPropagateException()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _removeTeamMemberUseCaseMock
            .Setup(x => x.ExecuteAsync(teamId, userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Team member not found"));

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _controller.RemoveTeamMember(teamId, userId, CancellationToken.None));
    }

    #endregion
}
