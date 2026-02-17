using FluentAssertions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Rides;
using Guinchei.Infrastructure.Eventing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Guinchei.Integration.Tests;

public sealed class PushNotificationEventHandlerTests
{
    [Fact]
    public async Task HandleRideOffered_ShouldSendPushToDriver()
    {
        var notificationService = new RecordingNotificationService();
        var handler = new PushNotificationEventHandler(
            NullLogger<PushNotificationEventHandler>.Instance,
            notificationService);

        var riderAccountId = Guid.NewGuid();
        var driverAccountId = Guid.NewGuid();
        var integrationEvent = new RideOfferedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            5000,
            riderAccountId,
            driverAccountId,
            420,
            65000,
            DateTimeOffset.UtcNow.AddSeconds(30),
            "-23.550520,-46.633308",
            "-23.562880,-46.654320",
            DateTimeOffset.UtcNow);

        await handler.HandleAsync(integrationEvent, CancellationToken.None);

        notificationService.Sent.Should().ContainSingle();
        notificationService.Sent[0].AccountIds.Should().ContainSingle().Which.Should().Be(driverAccountId);
        notificationService.Sent[0].Message.Data["type"].Should().Be("ride_offer");
    }

    [Fact]
    public async Task HandleRideExpired_ShouldSendPushToRider()
    {
        var notificationService = new RecordingNotificationService();
        var handler = new PushNotificationEventHandler(
            NullLogger<PushNotificationEventHandler>.Instance,
            notificationService);

        var riderAccountId = Guid.NewGuid();
        var integrationEvent = new RideExpiredIntegrationEvent(
            Guid.NewGuid(),
            riderAccountId,
            "Dispatch attempts exhausted",
            RideStatus.Expired,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

        await handler.HandleAsync(integrationEvent, CancellationToken.None);

        notificationService.Sent.Should().ContainSingle();
        notificationService.Sent[0].AccountIds.Should().ContainSingle().Which.Should().Be(riderAccountId);
        notificationService.Sent[0].Message.Data["type"].Should().Be("ride_expired");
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
}
