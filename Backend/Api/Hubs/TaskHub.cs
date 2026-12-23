using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Api.Hubs;

// Real-time channel: the server pushes "TaskChanged" to the people a change affects.
// Clients only listen; there are no methods for them to call.
[Authorize]
public class TaskHub : Hub
{
    public const string AdminsGroup = "admins";

    public static string UserGroup(string userId) => $"user:{userId}";

    public override async Task OnConnectedAsync()
    {
        var currentUser = Context.User?.GetCurrentUser();
        if (currentUser is null)
        {
            Context.Abort();
            return;
        }

        // Each user listens on their own group; admins also listen on the admins group
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(currentUser.Id), Context.ConnectionAborted);
        if (currentUser.IsAdmin)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup, Context.ConnectionAborted);
        }

        await base.OnConnectedAsync();
    }
}