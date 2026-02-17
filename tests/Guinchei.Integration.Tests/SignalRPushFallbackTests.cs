using FluentAssertions;
using Guinchei.Api.Realtime;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Application.Rides.Events;
using Guinchei.Infrastructure.Notifications;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;

namespace Guinchei.Integration.Tests;

public sealed class SignalRPushFallbackTests
{
    [Fact]
    public async Task RideOffered_ShouldSendSignalR_WhenDriverIsConnected()
    {
        var driverAccountId = Guid.NewGuid();
        var riderAccountId = Guid.NewGuid();

        var connectionTracker = new InMemoryConnectionTracker();
        connectionTracker.TrackConnection(driverAccountId, "conn-driver-1");

        var hubContext = new RecordingHubContext();
        var notificationService = new RecordingNotificationService();
        var handler = new SignalREventHandler(
            connectionTracker,
            hubContext,
            NullLogger<SignalREventHandler>.Instance,
            notificationService);

        var integrationEvent = new RideOfferedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            5000,
            riderAccountId,
            driverAccountId,
            350,
            58000,
            DateTimeOffset.UtcNow.AddSeconds(30),
            "-23.550520,-46.633308",
            "-23.562880,-46.654320",
            DateTimeOffset.UtcNow);

        await handler.HandleAsync(integrationEvent, CancellationToken.None);

        notificationService.Sent.Should().BeEmpty();
        hubContext.ClientRecorder.Sent.Should().ContainSingle();
        hubContext.ClientRecorder.Sent[0].Method.Should().Be("RideOffered");
        hubContext.ClientRecorder.Sent[0].Target.Should().Be(RideHubGroups.Driver(driverAccountId));
    }

    [Fact]
    public async Task RideOffered_ShouldSendPushFallback_WhenDriverIsDisconnected()
    {
        var driverAccountId = Guid.NewGuid();
        var riderAccountId = Guid.NewGuid();

        var connectionTracker = new InMemoryConnectionTracker();
        var hubContext = new RecordingHubContext();
        var notificationService = new RecordingNotificationService();
        var handler = new SignalREventHandler(
            connectionTracker,
            hubContext,
            NullLogger<SignalREventHandler>.Instance,
            notificationService);

        var integrationEvent = new RideOfferedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            2,
            8000,
            riderAccountId,
            driverAccountId,
            940,
            72000,
            DateTimeOffset.UtcNow.AddSeconds(45),
            "-23.550520,-46.633308",
            "-23.562880,-46.654320",
            DateTimeOffset.UtcNow);

        await handler.HandleAsync(integrationEvent, CancellationToken.None);

        hubContext.ClientRecorder.Sent.Should().BeEmpty();
        notificationService.Sent.Should().ContainSingle();
        notificationService.Sent[0].AccountIds.Should().ContainSingle().Which.Should().Be(driverAccountId);
        notificationService.Sent[0].Message.Data["type"].Should().Be("ride_offer");
    }

    private sealed class RecordingNotificationService : INotificationService
    {
        public List<SentNotification> Sent { get; } = [];

        public Task SendToAccountAsync(Guid accountId, NotificationMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(new SentNotification([accountId], message));
            return Task.CompletedTask;
        }

        public Task SendToManyAsync(
            IReadOnlyCollection<Guid> accountIds,
            NotificationMessage message,
            CancellationToken cancellationToken)
        {
            Sent.Add(new SentNotification(accountIds.ToArray(), message));
            return Task.CompletedTask;
        }
    }

    private sealed record SentNotification(IReadOnlyCollection<Guid> AccountIds, NotificationMessage Message);

    private sealed class RecordingHubContext : IHubContext<RideHub>
    {
        public RecordingHubContext()
        {
            ClientRecorder = new RecordingHubClients();
            Groups = new NoOpGroupManager();
        }

        public RecordingHubClients ClientRecorder { get; }

        public IHubClients Clients => ClientRecorder;

        public IGroupManager Groups { get; }
    }

    private sealed class RecordingHubClients : IHubClients
    {
        private static readonly IClientProxy EmptyProxy = new NoOpClientProxy();

        public List<HubSendRecord> Sent { get; } = [];

        public IClientProxy All => EmptyProxy;

        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => EmptyProxy;

        public IClientProxy Client(string connectionId) => EmptyProxy;

        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => EmptyProxy;

        public IClientProxy Group(string groupName) => new RecordingClientProxy(groupName, Sent);

        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => new RecordingClientProxy(groupName, Sent);

        public IClientProxy Groups(IReadOnlyList<string> groupNames) => EmptyProxy;

        public IClientProxy User(string userId) => EmptyProxy;

        public IClientProxy Users(IReadOnlyList<string> userIds) => EmptyProxy;
    }

    private sealed class RecordingClientProxy : IClientProxy
    {
        private readonly List<HubSendRecord> _sent;
        private readonly string _target;

        public RecordingClientProxy(string target, List<HubSendRecord> sent)
        {
            _target = target;
            _sent = sent;
        }

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            _sent.Add(new HubSendRecord(_target, method, args));
            return Task.CompletedTask;
        }
    }

    private sealed class NoOpClientProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class NoOpGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed record HubSendRecord(string Target, string Method, object?[] Args);
}
