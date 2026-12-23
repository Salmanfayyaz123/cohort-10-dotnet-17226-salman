using Api.DTOs.Tasks;
using Api.Extensions;
using Api.Middleware;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public class TaskTransferController(ITaskTransferService transferService) : ControllerBase
{
    private const long MaxImportBytes = 1024 * 1024; // 1 MB

    // GET /api/tasks/export?format=csv|xlsx|pdf&status=&priority=&categoryId=&search=&assignedToUserId=
    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] TaskQuery query, [FromQuery] string? format, CancellationToken cancellationToken)
    {
        var currentUser = User.GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var file = await transferService.ExportAsync(query, format, currentUser, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    // POST /api/tasks/import  (form field "file": a .csv or .xlsx up to 1 MB)
    [HttpPost("import")]
    [RequestSizeLimit(MaxImportBytes)]
    public async Task<ActionResult<TaskImportResultDto>> Import(IFormFile file, CancellationToken cancellationToken)
    {
        var currentUser = User.GetCurrentUser();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        if (file.Length == 0)
        {
            throw new BadRequestException("The file is empty.");
        }

        await using var stream = file.OpenReadStream();
        return Ok(await transferService.ImportAsync(stream, file.FileName, currentUser, cancellationToken));
    }
}