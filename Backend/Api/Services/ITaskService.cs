using Api.DTOs.Tasks;

namespace Api.Services;

public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskQuery query, CurrentUser currentUser, CancellationToken cancellationToken);
    Task<TaskDto> GetTaskAsync(int id, CurrentUser currentUser, CancellationToken cancellationToken);
    Task<TaskDto> CreateTaskAsync(TaskRequest request, CurrentUser currentUser, CancellationToken cancellationToken);
    Task<TaskDto> UpdateTaskAsync(int id, TaskRequest request, CurrentUser currentUser, CancellationToken cancellationToken);
    Task DeleteTaskAsync(int id, CurrentUser currentUser, CancellationToken cancellationToken);
}