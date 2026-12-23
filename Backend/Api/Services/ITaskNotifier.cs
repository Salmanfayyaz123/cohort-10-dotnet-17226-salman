namespace Api.Services;

public interface ITaskNotifier
{
    Task TaskChangedAsync(TaskChange change, CancellationToken cancellationToken);
}