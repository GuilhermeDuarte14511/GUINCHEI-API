using Guinchei.Api.Extensions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Guinchei.Api.Realtime;

[Authorize]
public sealed class RideHub : Hub
{
    private readonly IConnectionTracker _connectionTracker;

    public RideHub(IConnectionTracker connectionTracker)
    {
        _connectionTracker = connectionTracker;
    }

    public override async Task OnConnectedAsync()
    {
        var principal = Context.User ?? throw new HubException("Usuario autenticado nao encontrado na conexao.");
        var accountId = principal.GetRequiredAccountId();

        _connectionTracker.TrackConnection(accountId, Context.ConnectionId);

        if (principal.IsInRole(RoleNames.Driver))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, RideHubGroups.Driver(accountId));
        }

        if (principal.IsInRole(RoleNames.Rider))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, RideHubGroups.Rider(accountId));
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _connectionTracker.RemoveConnection(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public Task JoinRideGroup(Guid rideId)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, RideHubGroups.Ride(rideId));
    }

    public Task LeaveRideGroup(Guid rideId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, RideHubGroups.Ride(rideId));
    }

    public Task JoinDriverGroup()
    {
        var principal = Context.User ?? throw new HubException("Usuario autenticado nao encontrado na conexao.");
        var accountId = principal.GetRequiredAccountId();
        return Groups.AddToGroupAsync(Context.ConnectionId, RideHubGroups.Driver(accountId));
    }

    public Task JoinRiderGroup()
    {
        var principal = Context.User ?? throw new HubException("Usuario autenticado nao encontrado na conexao.");
        var accountId = principal.GetRequiredAccountId();
        return Groups.AddToGroupAsync(Context.ConnectionId, RideHubGroups.Rider(accountId));
    }
}
