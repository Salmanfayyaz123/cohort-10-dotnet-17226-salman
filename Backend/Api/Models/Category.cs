
using System.ComponentModel.DataAnnotations;

namespace Api.Models;

public class Category
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // All tasks in this category
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
