using Api.Data;
using Api.DTOs.Tasks;
using Api.Enums;
using Api.Middleware;
using Api.Models;
using Api.Services;
using Api.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Api.Tests.Services;

public sealed class TaskServiceTests : IDisposable
{
    private static readonly CurrentUser Admin = new("admin-1", IsAdmin: true);
    private static readonly CurrentUser Ali = new("user-1", IsAdmin: false);
    private static readonly CurrentUser Sara = new("user-2", IsAdmin: false);
    private const int WorkCategoryId = 10;

    private readonly AppDBContext _db = TestDb.Create();
    private readonly Mock<ITaskNotifier> _notifier = new();
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        _db.Users.AddRange(
            CreateUser(Admin.Id, "Admin"),
            CreateUser(Ali.Id, "Ali"),
            CreateUser(Sara.Id, "Sara"),
            CreateUser("inactive-1", "Old User", isActive: false));
        _db.Categories.Add(new Category { Id = WorkCategoryId, Name = "Work" });
        _db.SaveChanges();

        _service = new TaskService(_db, _notifier.Object, NullLogger<TaskService>.Instance);
    }

    public void Dispose() => _db.Dispose();

    private static AppUser CreateUser(string id, string name, bool isActive = true) => new()
    {
        Id = id,
        Name = name,
        Email = $"{id}@test.com",
        UserName = $"{id}@test.com",
        IsActive = isActive
    };

    private async Task<TaskItem> AddTaskAsync(
        string title, string assignedTo, string createdBy, TaskItemStatus status = TaskItemStatus.Pending)
    {
        var task = new TaskItem
        {
            Title = title,
            AssignedToUserId = assignedTo,
            CreatedByUserId = createdBy,
            Status = status
        };
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();

        // Forget tracked entities, so the service loads them fresh like in a real request
        _db.ChangeTracker.Clear();
        return task;
    }

    // ---------- Get ----------

    [Fact]
    public async Task GetTasksAsync_Admin_SeesAllTasks()
    {
        // Arrange
        await AddTaskAsync("Admin task", Admin.Id, Admin.Id);
        await AddTaskAsync("Ali task", Ali.Id, Admin.Id);
        await AddTaskAsync("Sara task", Sara.Id, Sara.Id);

        // Act
        var result = await _service.GetTasksAsync(new TaskQuery(), Admin, CancellationToken.None);

        // Assert
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task GetTasksAsync_User_SeesOnlyTasksAssignedToOrCreatedByThem()
    {
        // Arrange
        await AddTaskAsync("Assigned to Ali", Ali.Id, Admin.Id);
        await AddTaskAsync("Ali's own", Ali.Id, Ali.Id);
        await AddTaskAsync("Sara task", Sara.Id, Sara.Id);

        // Act
        var result = await _service.GetTasksAsync(new TaskQuery(), Ali, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, t => t.Title == "Sara task");
    }
        [Fact]
    public async Task GetTasksAsync_OverdueFilter_ReturnsOnlyPastDueUnfinishedTasks()
    {
        // Arrange
        var yesterday = DateTime.UtcNow.Date.AddDays(-1);
        _db.Tasks.AddRange(
            new TaskItem { Title = "Late", AssignedToUserId = Ali.Id, CreatedByUserId = Admin.Id, DueDate = yesterday },
            new TaskItem
            {
                Title = "Late but done", AssignedToUserId = Ali.Id, CreatedByUserId = Admin.Id,
                DueDate = yesterday, Status = TaskItemStatus.Completed
            },
            new TaskItem { Title = "Due tomorrow", AssignedToUserId = Ali.Id, CreatedByUserId = Admin.Id, DueDate = yesterday.AddDays(2) },
            new TaskItem { Title = "No due date", AssignedToUserId = Ali.Id, CreatedByUserId = Admin.Id });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        // Act
        var result = await _service.GetTasksAsync(new TaskQuery { Overdue = true }, Admin, CancellationToken.None);

        // Assert
        Assert.Equal("Late", Assert.Single(result).Title);
    }

    [Fact]
    public async Task GetTasksAsync_StatusAndSearch_ReturnsOnlyMatchingTasks()
    {
        // Arrange
        await AddTaskAsync("Fix login bug", Ali.Id, Admin.Id, TaskItemStatus.InProgress);
        await AddTaskAsync("Fix layout bug", Ali.Id, Admin.Id, TaskItemStatus.Pending);
        await AddTaskAsync("Write report", Ali.Id, Admin.Id, TaskItemStatus.InProgress);
        var query = new TaskQuery { Status = TaskItemStatus.InProgress, Search = "bug" };

        // Act
        var result = await _service.GetTasksAsync(query, Admin, CancellationToken.None);

        // Assert
        var task = Assert.Single(result);
        Assert.Equal("Fix login bug", task.Title);
    }

    [Fact]
    public async Task GetTaskAsync_UserAsksForSomeoneElsesTask_ThrowsNotFound()
    {
        // Arrange
        var task = await AddTaskAsync("Sara task", Sara.Id, Sara.Id);

        // Act + Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetTaskAsync(task.Id, Ali, CancellationToken.None));
    }

    // ---------- Create ----------

    [Fact]
    public async Task CreateTaskAsync_UserWithoutAssignee_AssignsTaskToThemselves()
    {
        // Arrange
        var request = new TaskRequest { Title = "  My task  " };

        // Act
        var result = await _service.CreateTaskAsync(request, Ali, CancellationToken.None);

        // Assert
        Assert.Equal("My task", result.Title);   // trimmed
        Assert.Equal(Ali.Id, result.AssignedToUserId);
        Assert.Equal(Ali.Id, result.CreatedByUserId);
        Assert.Equal(TaskItemStatus.Pending, result.Status);
    }

    [Fact]
    public async Task CreateTaskAsync_AdminAssignsToUser_SavesAssigneeCreatorAndCategory()
    {
        // Arrange
        var request = new TaskRequest
        {
            Title = "Fix bug",
            AssignedToUserId = Ali.Id,
            CategoryId = WorkCategoryId,
            Priority = TaskPriority.High
        };

        // Act
        var result = await _service.CreateTaskAsync(request, Admin, CancellationToken.None);

        // Assert
        Assert.Equal(Ali.Id, result.AssignedToUserId);
        Assert.Equal("Ali", result.AssignedToName);
        Assert.Equal(Admin.Id, result.CreatedByUserId);
        Assert.Equal("Work", result.CategoryName);
        Assert.Equal(TaskPriority.High, result.Priority);
    }

    [Fact]
    public async Task CreateTaskAsync_UserAssignsToSomeoneElse_ThrowsUnauthorizedAccess()
    {
        // Arrange
        var request = new TaskRequest { Title = "Hack", AssignedToUserId = Admin.Id };

        // Act + Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.CreateTaskAsync(request, Ali, CancellationToken.None));
        Assert.False(await _db.Tasks.AnyAsync());
    }

    [Theory]
    [InlineData("missing-user")]
    [InlineData("inactive-1")]
    public async Task CreateTaskAsync_AssigneeMissingOrInactive_ThrowsBadRequest(string assigneeId)
    {
        // Arrange
        var request = new TaskRequest { Title = "Fix bug", AssignedToUserId = assigneeId };

        // Act + Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.CreateTaskAsync(request, Admin, CancellationToken.None));
    }

    [Fact]
    public async Task CreateTaskAsync_UnknownCategory_ThrowsBadRequest()
    {
        // Arrange
        var request = new TaskRequest { Title = "Fix bug", CategoryId = 999 };

        // Act + Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.CreateTaskAsync(request, Ali, CancellationToken.None));
    }

    [Fact]
    public async Task CreateTaskAsync_DueDateInPast_ThrowsBadRequest()
    {
        // Arrange
        var request = new TaskRequest { Title = "Old", DueDate = DateTime.UtcNow.AddDays(-1) };

        // Act + Assert
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.CreateTaskAsync(request, Ali, CancellationToken.None));
        Assert.Equal("Due date cannot be in the past.", ex.Message);
    }

    // ---------- Update ----------

    [Fact]
    public async Task UpdateTaskAsync_AssignedUser_CanChangeStatus()
    {
        // Arrange
        var task = await AddTaskAsync("Fix bug", Ali.Id, Admin.Id);
        var request = new TaskRequest { Title = "Fix bug", Status = TaskItemStatus.InProgress };

        // Act
        var result = await _service.UpdateTaskAsync(task.Id, request, Ali, CancellationToken.None);

        // Assert
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(Ali.Id, result.AssignedToUserId);
    }

    [Fact]
    public async Task UpdateTaskAsync_AdminLeavesAssigneeEmpty_KeepsCurrentAssignee()
    {
        // Arrange
        var task = await AddTaskAsync("Fix bug", Ali.Id, Admin.Id);
        var request = new TaskRequest { Title = "Fix bug quickly" };

        // Act
        var result = await _service.UpdateTaskAsync(task.Id, request, Admin, CancellationToken.None);

        // Assert
        Assert.Equal("Fix bug quickly", result.Title);
        Assert.Equal(Ali.Id, result.AssignedToUserId);
    }

    [Fact]
    public async Task UpdateTaskAsync_UserEditsSomeoneElsesTask_ThrowsNotFound()
    {
        // Arrange
        var task = await AddTaskAsync("Sara task", Sara.Id, Sara.Id);
        var request = new TaskRequest { Title = "Changed" };

        // Act + Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateTaskAsync(task.Id, request, Ali, CancellationToken.None));
    }
        [Fact]
    public async Task UpdateTaskAsync_CreatorReassignsAdminAssignedTaskToThemselves_ThrowsUnauthorizedAccess()
    {
        // Arrange: Ali created the task, then an admin gave it to Sara
        var task = await AddTaskAsync("Ali's idea", Sara.Id, Ali.Id);
        var request = new TaskRequest { Title = "Ali's idea", AssignedToUserId = Ali.Id };

        // Act + Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.UpdateTaskAsync(task.Id, request, Ali, CancellationToken.None));

        var saved = await _db.Tasks.AsNoTracking().SingleAsync(t => t.Id == task.Id);
        Assert.Equal(Sara.Id, saved.AssignedToUserId);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task DeleteTaskAsync_UserDeletesTaskAdminAssigned_ThrowsUnauthorizedAccess()
    {
        // Arrange
        var task = await AddTaskAsync("Fix bug", Ali.Id, Admin.Id);

        // Act + Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.DeleteTaskAsync(task.Id, Ali, CancellationToken.None));
        Assert.Equal(1, await _db.Tasks.CountAsync());
    }

    [Fact]
    public async Task DeleteTaskAsync_UserDeletesOwnTask_RemovesIt()
    {
        // Arrange
        var task = await AddTaskAsync("My task", Ali.Id, Ali.Id);

        // Act
        await _service.DeleteTaskAsync(task.Id, Ali, CancellationToken.None);

        // Assert
        Assert.False(await _db.Tasks.AnyAsync());
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskDoesNotExist_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.DeleteTaskAsync(999, Admin, CancellationToken.None));
    }
}