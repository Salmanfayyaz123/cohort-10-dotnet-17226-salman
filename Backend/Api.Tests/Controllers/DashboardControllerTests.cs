using System.Security.Claims;
using Api.Controllers;
using Api.DTOs.Dashboard;
using Api.Services;
using Api.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Api.Tests.Controllers;

public class DashboardControllerTests
{
    private readonly Mock<IDashboardService> _dashboardService = new();
    private readonly DashboardController _controller;

    public DashboardControllerTests()
    {
        _controller = new DashboardController(_dashboardService.Object);
    }

    private void SetLoggedInUser(ClaimsPrincipal user)
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task GetCounts_NoUserIdInToken_ReturnsUnauthorized()
    {
        // Arrange
        SetLoggedInUser(new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        var result = await _controller.GetCounts(CancellationToken.None);

        // Assert
        Assert.IsType<UnauthorizedResult>(result.Result);
    }

    [Fact]
    public async Task GetCounts_UserToken_ReturnsTheirCounts()
    {
        // Arrange
        SetLoggedInUser(TestHelpers.CreatePrincipal("user-1", "Ali", "ali@test.com", "User"));
        _dashboardService
            .Setup(s => s.GetCountsAsync(new CurrentUser("user-1", false), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardCountsDto { Total = 3, Pending = 1, InProgress = 1, Completed = 1 });

        // Act
        var result = await _controller.GetCounts(CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var counts = Assert.IsType<DashboardCountsDto>(ok.Value);
        Assert.Equal(3, counts.Total);
    }
}