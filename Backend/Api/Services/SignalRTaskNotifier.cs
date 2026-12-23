using Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Api.Services;

public class SignalRTaskNotifier(IHubContext<TaskHub> hubContext, ILogger<SignalRTaskNotifier> logger) : ITaskNotifier
{
    public async Task TaskChangedAsync(TaskChange change, CancellationToken cancellationToken)
    {
        var groups = change.UserIds
            .Distinct()
            .Select(TaskHub.UserGroup)
            .Append(TaskHub.AdminsGroup)
            .ToList();

        try
        {
            await hubContext.Clients.Groups(groups)
                .SendAsync("TaskChanged", new { change.Type, change.TaskId }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The change is already saved; a failed live update must not turn it into an error
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Could not send real-time update for task {TaskId}", change.TaskId);
            }
        }
    }
}