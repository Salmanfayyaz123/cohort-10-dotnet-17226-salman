using Api.Data;
using Api.DTOs.Dashboard;
using Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class DashboardService(AppDBContext db) : IDashboardService
{
    public async Task<DashboardCountsDto> GetCountsAsync(CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var tasks = db.Tasks.AsNoTracking().WhereVisibleTo(currentUser);

        // One query: number of tasks per status
        var countsByStatus = await tasks
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var today = DateTime.UtcNow.Date;
        var overdue = await tasks.CountAsync(
            t => t.DueDate < today && t.Status != TaskItemStatus.Completed, cancellationToken);

        var pending = countsByStatus.GetValueOrDefault(TaskItemStatus.Pending);
        var inProgress = countsByStatus.GetValueOrDefault(TaskItemStatus.InProgress);
        var completed = countsByStatus.GetValueOrDefault(TaskItemStatus.Completed);

        return new DashboardCountsDto
        {
            Pending = pending,
            InProgress = inProgress,
            Completed = completed,
            Total = pending + inProgress + completed,
            Overdue = overdue
        };
    }
}