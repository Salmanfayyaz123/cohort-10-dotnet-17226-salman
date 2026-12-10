using System.ComponentModel.DataAnnotations;
using Api.Enums;

namespace Api.DTOs.Tasks;


// GET /api/tasks?status=Pending&priority=High&categoryId=1&search=report
public class TaskQuery
{
    public TaskItemStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public int? CategoryId { get; set; }

    [MaxLength(100)]
    public string? Search { get; set; }

    // Admin only: show one user's tasks
    [MaxLength(450)]
    public string? AssignedToUserId { get; set; }
}
