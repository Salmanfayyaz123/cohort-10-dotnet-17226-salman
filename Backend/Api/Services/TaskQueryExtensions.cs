using Api.Models;

namespace Api.Services;

public static class TaskQueryExtensions
{
    // Admin: every task. User: tasks assigned to them or created by them.
    public static IQueryable<TaskItem> WhereVisibleTo(this IQueryable<TaskItem> tasks, CurrentUser currentUser) =>
        currentUser.IsAdmin
            ? tasks
            : tasks.Where(t => t.AssignedToUserId == currentUser.Id || t.CreatedByUserId == currentUser.Id);
}
