using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DFS.Api.Hubs;

[Authorize]
public sealed class SimulationHub : Hub
{
    public async Task JoinRun(string runId)
        => await Groups.AddToGroupAsync(Context.ConnectionId, $"sim-{runId}");

    public async Task LeaveRun(string runId)
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"sim-{runId}");
}
