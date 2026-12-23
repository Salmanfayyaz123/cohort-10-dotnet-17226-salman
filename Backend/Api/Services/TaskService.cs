using System.Linq.Expressions;
using Api.Data;
using Api.DTOs.Tasks;
using Api.Middleware;
using Api.Models;
using Microsoft.EntityFrameworkCore;
using Api.Enums;
namespace Api.Services;

public class TaskService(AppDBContext db, ITaskNotifier notifier, ILogger<TaskService> logger) : ITaskService
{
    // Converts a TaskItem to a TaskDto inside the SQL query, so only the needed columns are loaded
    private static readonly Expression<Func<TaskItem, TaskDto>> ToDto = t => new TaskDto
    {
        Id = t.Id,
        Title = t.Title,
        Description = t.Description,
        Status = t.Status,
        Priority = t.Priority,
        DueDate = t.DueDate,
        CategoryId = t.CategoryId,
        CategoryName = t.Category != null ? t.Category.Name : null,
        AssignedToUserId = t.AssignedToUserId,
        AssignedToName = t.AssignedToUser.Name,
        AssignedToEmail = t.AssignedToUser.Email ?? string.Empty,
        CreatedByUserId = t.CreatedByUserId,
        CreatedByName = t.CreatedByUser.Name,
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt
    };

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(
        TaskQuery query, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var tasks = VisibleTo(currentUser);

        if (query.Status is not null)
        {
            tasks = tasks.Where(t => t.Status == query.Status);
        }

        if (query.Priority is not null)
        {
            tasks = tasks.Where(t => t.Priority == query.Priority);
        }

        if (query.CategoryId is not null)
        {
            tasks = tasks.Where(t => t.CategoryId == query.CategoryId);
        }

        // Only an admin can look at another user's tasks
        if (currentUser.IsAdmin && !string.IsNullOrWhiteSpace(query.AssignedToUserId))
        {
            tasks = tasks.Where(t => t.AssignedToUserId == query.AssignedToUserId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            tasks = tasks.Where(t =>
                t.Title.Contains(search) ||
                (t.Description != null && t.Description.Contains(search)));
        }
                if (query.Overdue == true)
        {
            var today = DateTime.UtcNow.Date;
            tasks = tasks.Where(t => t.DueDate < today && t.Status != TaskItemStatus.Completed);
        }
        // Tasks with a due date first (soonest at the top), then the newest
        return await tasks
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.CreatedAt)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskDto> GetTaskAsync(int id, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var task = await VisibleTo(currentUser)
            .Where(t => t.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);

        return task ?? throw new NotFoundException($"Task {id} not found.");
    }

    public async Task<TaskDto> CreateTaskAsync(
        TaskRequest request, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        // Empty = the task is for the person creating it
        var assignedToUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId)
            ? currentUser.Id
            : await ResolveAssigneeAsync(request.AssignedToUserId, currentUser, cancellationToken);

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        EnsureDueDateNotInPast(request.DueDate);

        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Status = request.Status,
            Priority = request.Priority,
            DueDate = request.DueDate,
            CategoryId = request.CategoryId,
            AssignedToUserId = assignedToUserId,
            CreatedByUserId = currentUser.Id,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);

               if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Task {TaskId} created by {UserId} for {AssignedToUserId}",
                task.Id, currentUser.Id, assignedToUserId);
        }
                await notifier.TaskChangedAsync(
            new TaskChange(TaskChangeTypes.Created, task.Id, [assignedToUserId, currentUser.Id]), cancellationToken);
        return await GetTaskAsync(task.Id, currentUser, cancellationToken);
    }

    public async Task<TaskDto> UpdateTaskAsync(
        int id, TaskRequest request, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var task = await FindEditableTaskAsync(id, currentUser, cancellationToken);
         var previousAssigneeId = task.AssignedToUserId;
        // Empty or unchanged = keep the current assignee. Changing it is admin-only,
        // even for the user who created the task.
        if (!string.IsNullOrWhiteSpace(request.AssignedToUserId) && request.AssignedToUserId != task.AssignedToUserId)
        {
            if (!currentUser.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only an admin can change who a task is assigned to.");
            }

            task.AssignedToUserId = await ResolveAssigneeAsync(request.AssignedToUserId, currentUser, cancellationToken);
        }

        if (request.CategoryId != task.CategoryId)
        {
            await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        }

        // Only check the date if it changed, so an overdue task can still be edited
        if (request.DueDate != task.DueDate)
        {
            EnsureDueDateNotInPast(request.DueDate);
        }

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Status = request.Status;
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.CategoryId = request.CategoryId;
        task.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

              if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Task {TaskId} updated by {UserId}", task.Id, currentUser.Id);
        }
                // Also tell the previous assignee, so the task leaves their list if it was reassigned
        await notifier.TaskChangedAsync(
            new TaskChange(TaskChangeTypes.Updated, task.Id, [task.AssignedToUserId, previousAssigneeId, task.CreatedByUserId]),
            cancellationToken);
        return await GetTaskAsync(task.Id, currentUser, cancellationToken);
    }

    public async Task DeleteTaskAsync(int id, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var task = await FindEditableTaskAsync(id, currentUser, cancellationToken);

        // A user can't delete a task an admin gave them; only its creator or an admin can
        if (!currentUser.IsAdmin && task.CreatedByUserId != currentUser.Id)
        {
            throw new UnauthorizedAccessException("You can only delete tasks you created.");
        }
        await notifier.TaskChangedAsync(
        new TaskChange(TaskChangeTypes.Deleted, id, [task.AssignedToUserId, task.CreatedByUserId]), cancellationToken);
        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);

                if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Task {TaskId} deleted by {UserId}", id, currentUser.Id);
        }
    }

    // Admin: every task. User: tasks assigned to them or created by them.
      private IQueryable<TaskItem> VisibleTo(CurrentUser currentUser) =>
        db.Tasks.AsNoTracking().WhereVisibleTo(currentUser);

    // Loads the task for editing; a user gets 404 for tasks that aren't theirs
    private async Task<TaskItem> FindEditableTaskAsync(int id, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        var canAccess = task is not null &&
            (currentUser.IsAdmin || task.AssignedToUserId == currentUser.Id || task.CreatedByUserId == currentUser.Id);

        if (!canAccess)
        {
            throw new NotFoundException($"Task {id} not found.");
        }

        return task!;
    }

    private async Task<string> ResolveAssigneeAsync(string userId, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        if (userId == currentUser.Id)
        {
            return userId;
        }

        if (!currentUser.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only an admin can assign tasks to other users.");
        }

        var userExists = await db.Users.AnyAsync(u => u.Id == userId && u.IsActive, cancellationToken);
        if (!userExists)
        {
            throw new BadRequestException($"User '{userId}' does not exist or is inactive.");
        }

        return userId;
    }

    private async Task EnsureCategoryExistsAsync(int? categoryId, CancellationToken cancellationToken)
    {
        if (categoryId is null)
        {
            return;
        }

        var exists = await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken);
        if (!exists)
        {
            throw new BadRequestException($"Category {categoryId} does not exist.");
        }
    }

    private static void EnsureDueDateNotInPast(DateTime? dueDate)
    {
        if (dueDate is not null && dueDate.Value.Date < DateTime.UtcNow.Date)
        {
            throw new BadRequestException("Due date cannot be in the past.");
        }
    }

  
}