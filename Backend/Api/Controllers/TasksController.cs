using System.Security.Claims;
using Api.DTOs.Tasks;
using Api.Enums;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]   // any logged-in user; the service decides what each one may see and change
public class TasksController(ITaskService taskService) : ControllerBase
{
    // GET /api/tasks?status=&priority=&categoryId=&search=&assignedToUserId=
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> GetAll([FromQuery] TaskQuery query, CancellationToken cancellationToken)
    {
        var currentUser = GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        return Ok(await taskService.GetTasksAsync(query, currentUser, cancellationToken));
    }

    // GET /api/tasks/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var currentUser = GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        return Ok(await taskService.GetTaskAsync(id, currentUser, cancellationToken));
    }

    // POST /api/tasks
    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(TaskRequest request, CancellationToken cancellationToken)
    {
        var currentUser = GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var task = await taskService.CreateTaskAsync(request, currentUser, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    // PUT /api/tasks/5
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskDto>> Update(int id, TaskRequest request, CancellationToken cancellationToken)
    {
        var currentUser = GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        return Ok(await taskService.UpdateTaskAsync(id, request, currentUser, cancellationToken));
    }

    // DELETE /api/tasks/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var currentUser = GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        await taskService.DeleteTaskAsync(id, currentUser, cancellationToken);
        return NoContent();
    }

    // Reads the user's Id and role from the JWT
    private CurrentUser? GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return new CurrentUser(userId, User.IsInRole(nameof(UserRole.Admin)));
    }
}