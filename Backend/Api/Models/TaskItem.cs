
using System.ComponentModel.DataAnnotations;
using Api.Enums;

namespace Api.Models;

public class TaskItem
{
 public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public TaskItemStatus Status { get; set; } = TaskItemStatus.Pending;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueDate { get; set; }

    // Optional category
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    // Who the task is for
    [Required]
    [MaxLength(450)]
    public string AssignedToUserId { get; set; } = string.Empty;
    public AppUser AssignedToUser { get; set; } = null!;

    // Who created it (an admin, or the user themselves)
    [Required]
    [MaxLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;
    public AppUser CreatedByUser { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
