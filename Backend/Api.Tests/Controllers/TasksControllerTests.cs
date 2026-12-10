using System.Security.Claims;
using Api.Controllers;
using Api.DTOs.Tasks;
using Api.Services;
using Api.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Api.Tests.Controllers;

public class TasksControllerTests
{
    private readonly Mock<ITaskService> _taskService = new();
    private readonly TasksController _controller;

    public TasksControllerTests()
    {
        _controller = new TasksController(_taskService.Object);
    }

    private void SetLoggedInUser(ClaimsPrincipal user)
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task GetAll_NoUserIdInToken_ReturnsUnauthorized()
    {
        // Arrange
        SetLoggedInUser(new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        var result = await _controller.GetAll(new TaskQuery(), CancellationToken.None);

        // Assert
        Assert.IsType<UnauthorizedResult>(result.Result);
        _taskService.Verify(s => s.GetTasksAsync(
            It.IsAny<TaskQuery>(), It.IsAny<CurrentUser>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAll_AdminToken_PassesAdminToService()
    {
        // Arrange
        SetLoggedInUser(TestHelpers.CreatePrincipal("admin-1", "Admin", "admin@test.com", "Admin"));
        _taskService
            .Setup(s => s.GetTasksAsync(It.IsAny<TaskQuery>(), It.IsAny<CurrentUser>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskDto>());

        // Act
        var result = await _controller.GetAll(new TaskQuery(), CancellationToken.None);

        // Assert
        Assert.IsType<OkObjectResult>(result.Result);
        _taskService.Verify(s => s.GetTasksAsync(
            It.IsAny<TaskQuery>(), new CurrentUser("admin-1", true), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_ValidRequest_Returns201WithLinkToTheTask()
    {
        // Arrange
        SetLoggedInUser(TestHelpers.CreatePrincipal("user-1", "Ali", "ali@test.com", "User"));
        var request = new TaskRequest { Title = "My task" };
        _taskService
            .Setup(s => s.CreateTaskAsync(request, new CurrentUser("user-1", false), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaskDto { Id = 7, Title = "My task" });

        // Act
        var result = await _controller.Create(request, CancellationToken.None);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(TasksController.GetById), created.ActionName);
        Assert.Equal(7, created.RouteValues!["id"]);
    }

    [Fact]
    public async Task Delete_ExistingTask_ReturnsNoContent()
    {
        // Arrange
        SetLoggedInUser(TestHelpers.CreatePrincipal("user-1", "Ali", "ali@test.com", "User"));

        // Act
        var result = await _controller.Delete(7, CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);
        _taskService.Verify(s => s.DeleteTaskAsync(
            7, new CurrentUser("user-1", false), It.IsAny<CancellationToken>()), Times.Once);
    }
}