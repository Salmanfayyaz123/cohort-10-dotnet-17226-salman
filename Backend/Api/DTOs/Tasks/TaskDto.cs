using Api.Enums;

namespace Api.DTOs.Tasks;

public class TaskDto
{
 public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskItemStatus Status { get; set; }
    public TaskPriority Priority { get; set; }
    public DateTime? DueDate { get; set; }

    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }

    public string AssignedToUserId { get; set; } = string.Empty;
    public string AssignedToName { get; set; } = string.Empty;
    public string AssignedToEmail { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
