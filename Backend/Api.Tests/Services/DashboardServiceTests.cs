using Api.Data;
using Api.Enums;
using Api.Models;
using Api.Services;
using Api.Tests.Helpers;

namespace Api.Tests.Services;

public sealed class DashboardServiceTests : IDisposable
{
    private static readonly CurrentUser Admin = new("admin-1", IsAdmin: true);
    private static readonly CurrentUser Ali = new("user-1", IsAdmin: false);
    private static readonly CurrentUser Sara = new("user-2", IsAdmin: false);

    private readonly AppDBContext _db = TestDb.Create();
    private readonly DashboardService _service;

    public DashboardServiceTests()
    {
        var yesterday = DateTime.UtcNow.AddDays(-1);

        // Ali: 1 pending (overdue), 1 in progress, 1 completed (past due, but done, so not overdue)
        // Sara: 1 pending
        _db.Tasks.AddRange(
            CreateTask(Ali.Id, TaskItemStatus.Pending, yesterday),
            CreateTask(Ali.Id, TaskItemStatus.InProgress),
            CreateTask(Ali.Id, TaskItemStatus.Completed, yesterday),
            CreateTask(Sara.Id, TaskItemStatus.Pending));
        _db.SaveChanges();

        _service = new DashboardService(_db);
    }

    public void Dispose() => _db.Dispose();

    private static TaskItem CreateTask(string assignedTo, TaskItemStatus status, DateTime? dueDate = null) => new()
    {
        Title = $"{status} task",
        AssignedToUserId = assignedTo,
        CreatedByUserId = Admin.Id,
        Status = status,
        DueDate = dueDate
    };

    [Fact]
    public async Task GetCountsAsync_Admin_CountsAllTasks()
    {
        // Act
        var result = await _service.GetCountsAsync(Admin, CancellationToken.None);

        // Assert
        Assert.Equal(4, result.Total);
        Assert.Equal(2, result.Pending);
        Assert.Equal(1, result.InProgress);
        Assert.Equal(1, result.Completed);
        Assert.Equal(1, result.Overdue);
    }

    [Fact]
    public async Task GetCountsAsync_User_CountsOnlyTheirOwnTasks()
    {
        // Act
        var result = await _service.GetCountsAsync(Ali, CancellationToken.None);

        // Assert
        Assert.Equal(3, result.Total);
        Assert.Equal(1, result.Pending);
        Assert.Equal(1, result.InProgress);
        Assert.Equal(1, result.Completed);
        Assert.Equal(1, result.Overdue);
    }

    [Fact]
    public async Task GetCountsAsync_UserWithNoOverdueTasks_ReturnsZeroOverdue()
    {
        // Act
        var result = await _service.GetCountsAsync(Sara, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.Total);
        Assert.Equal(0, result.Overdue);
    }
}