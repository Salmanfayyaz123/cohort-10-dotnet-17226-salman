using Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Data.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
 public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks");

        // Save enums as text ("InProgress") instead of numbers, so the table is readable in SSMS
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);

        // Deleting a category keeps its tasks, just without a category
        builder.HasOne(t => t.Category)
            .WithMany(c => c.Tasks)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // Two links to the users table: Restrict avoids SQL Server's "multiple cascade paths" error,
        // and stops a user being deleted while they still have tasks
        builder.HasOne(t => t.AssignedToUser)
            .WithMany()
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.CreatedByUser)
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Speeds up "my tasks by status" (dashboard counts and the filtered task list)
        builder.HasIndex(t => new { t.AssignedToUserId, t.Status });
        builder.HasIndex(t => t.CreatedByUserId);
        builder.HasIndex(t => t.DueDate);
    }
}
