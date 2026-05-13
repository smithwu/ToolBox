using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ToolBox.Api.Hubs;

[Authorize]
public sealed class TaskHub : Hub
{
    public const string DashboardGroup = "dashboard";

    public Task SubscribeTask(string taskId) => Groups.AddToGroupAsync(Context.ConnectionId, taskId);

    public Task UnsubscribeTask(string taskId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, taskId);

    public Task SubscribeDashboard() => Groups.AddToGroupAsync(Context.ConnectionId, DashboardGroup);

    public Task UnsubscribeDashboard() => Groups.RemoveFromGroupAsync(Context.ConnectionId, DashboardGroup);
}
