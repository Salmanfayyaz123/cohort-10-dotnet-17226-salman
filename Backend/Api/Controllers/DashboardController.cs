using Api.DTOs.Dashboard;
using Api.Extensions;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    // GET /api/dashboard/counts  (admin: all tasks, user: their own)
    [HttpGet("counts")]
    public async Task<ActionResult<DashboardCountsDto>> GetCounts(CancellationToken cancellationToken)
    {
        var currentUser = User.GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        return Ok(await dashboardService.GetCountsAsync(currentUser, cancellationToken));
    }
}