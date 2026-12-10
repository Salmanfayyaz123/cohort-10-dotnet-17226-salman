
using System.ComponentModel.DataAnnotations;
using Api.Enums;

namespace Api.DTOs.Tasks;

// Body for POST /api/tasks and PUT /api/tasks/{id}
public class TaskRequest
{
  [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [EnumDataType(typeof(TaskItemStatus))]
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Pending;

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? DueDate { get; set; }

    public int? CategoryId { get; set; }

    // Admin only: who the task is for. Empty = yourself (create) or unchanged (update)
    [MaxLength(450)]
    public string? AssignedToUserId { get; set; }
}
