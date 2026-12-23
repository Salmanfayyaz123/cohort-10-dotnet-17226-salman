using System.ComponentModel.DataAnnotations;
using Api.Enums;

namespace Api.DTOs.Tasks;

// GET /api/tasks?status=Pending&priority=High&categoryId=1&search=report&overdue=true
public class TaskQuery
{
    public TaskItemStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public int? CategoryId { get; set; }

    // true: only tasks past their due date that aren't completed (same rule as the dashboard)
    public bool? Overdue { get; set; }

    [MaxLength(100)]
    public string? Search { get; set; }

    // Admin only: show one user's tasks
    [MaxLength(450)]
    public string? AssignedToUserId { get; set; }
}