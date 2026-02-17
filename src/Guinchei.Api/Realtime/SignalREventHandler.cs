using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Application.Rides.Events;
using Microsoft.AspNetCore.SignalR;

namespace Guinchei.Api.Realtime;

public sealed class SignalREventHandler :
    IEventHandler<RideCreatedIntegrationEvent>,
    IEventHandler<RideOfferedIntegrationEvent>,
    IEventHandler<RideAcceptedIntegrationEvent>,
    IEventHandler<RideStatusChangedIntegrationEvent>,
    IEventHandler<RideCanceledIntegrationEvent>,
    IEventHandler<RideExpiredIntegrationEvent>
{
    private readonly IConnectionTracker _connectionTracker;
    private readonly IHubContext<RideHub> _hubContext;
    private readonly ILogger<SignalREventHandler> _logger;
    private readonly INotificationService _notificationService;

    public SignalREventHandler(
        IConnectionTracker connectionTracker,
        IHubContext<RideHub> hubContext,
        ILogger<SignalREventHandler> logger,
        INotificationService notificationService)
    {
        _connectionTracker = connectionTracker;
        _hubContext = hubContext;
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task HandleAsync(RideCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(RideHubGroups.Rider(integrationEvent.RiderAccountId))
            .SendAsync("RideCreated", integrationEvent, cancellationToken);

        await _hubContext.Clients.Group(RideHubGroups.Ride(integrationEvent.RideId))
            .SendAsync("RideCreated", integrationEvent, cancellationToken);

        _logger.LogInformation(
            "Evento RideCreated enviado em tempo real. RideId: {RideId}, RiderAccountId: {RiderAccountId}",
            integrationEvent.RideId,
            integrationEvent.RiderAccountId);
    }

    public async Task HandleAsync(RideOfferedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        if (_connectionTracker.IsConnected(integrationEvent.DriverAccountId))
        {
            await _hubContext.Clients.Group(RideHubGroups.Driver(integrationEvent.DriverAccountId))
                .SendAsync("RideOffered", integrationEvent, cancellationToken);

            _logger.LogInformation(
                "RideOffered enviado via SignalR. RideId: {RideId}, DriverAccountId: {DriverAccountId}, Attempt: {AttemptNumber}",
                integrationEvent.RideId,
                integrationEvent.DriverAccountId,
                integrationEvent.AttemptNumber);

            return;
        }

        var notification = new NotificationMessage(
            "Nova oferta de corrida",
            "Ha uma corrida aguardando aceite.",
            new Dictionary<string, string>
            {
                ["type"] = "ride_offer",
                ["rideId"] = integrationEvent.RideId.ToString("D"),
                ["dispatchId"] = integrationEvent.DispatchId.ToString("D"),
                ["attemptNumber"] = integrationEvent.AttemptNumber.ToString(),
                ["expiresAt"] = integrationEvent.ExpiresAt.ToString("O"),
                ["origin"] = integrationEvent.Origin,
                ["destination"] = integrationEvent.Destination
            });

        await _notificationService.SendToAccountAsync(integrationEvent.DriverAccountId, notification, cancellationToken);

        _logger.LogInformation(
            "RideOffered enviado via push fallback. RideId: {RideId}, DriverAccountId: {DriverAccountId}, Attempt: {AttemptNumber}",
            integrationEvent.RideId,
            integrationEvent.DriverAccountId,
            integrationEvent.AttemptNumber);
    }

    public async Task HandleAsync(RideAcceptedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(RideHubGroups.Ride(integrationEvent.RideId))
            .SendAsync("RideAccepted", integrationEvent, cancellationToken);

        await _hubContext.Clients.Group(RideHubGroups.Rider(integrationEvent.RiderAccountId))
            .SendAsync("RideAccepted", integrationEvent, cancellationToken);

        await _hubContext.Clients.Group(RideHubGroups.Driver(integrationEvent.DriverAccountId))
            .SendAsync("RideAccepted", integrationEvent, cancellationToken);

        await NotifyRiderIfOfflineAsync(
            integrationEvent.RiderAccountId,
            new NotificationMessage(
                "Corrida aceita",
                "Um motorista aceitou sua corrida.",
                new Dictionary<string, string>
                {
                    ["type"] = "ride_accepted",
                    ["rideId"] = integrationEvent.RideId.ToString("D"),
                    ["driverAccountId"] = integrationEvent.DriverAccountId.ToString("D"),
                    ["acceptedAt"] = integrationEvent.AcceptedAt.ToString("O")
                }),
            cancellationToken);

        _logger.LogInformation(
            "Evento RideAccepted enviado em tempo real. RideId: {RideId}, DriverAccountId: {DriverAccountId}",
            integrationEvent.RideId,
            integrationEvent.DriverAccountId);
    }

    public async Task HandleAsync(RideStatusChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(RideHubGroups.Ride(integrationEvent.RideId))
            .SendAsync("RideStatusChanged", integrationEvent, cancellationToken);

        await _hubContext.Clients.Group(RideHubGroups.Rider(integrationEvent.RiderAccountId))
            .SendAsync("RideStatusChanged", integrationEvent, cancellationToken);

        if (integrationEvent.DriverAccountId.HasValue)
        {
            await _hubContext.Clients.Group(RideHubGroups.Driver(integrationEvent.DriverAccountId.Value))
                .SendAsync("RideStatusChanged", integrationEvent, cancellationToken);
        }

        _logger.LogInformation(
            "Evento RideStatusChanged enviado em tempo real. RideId: {RideId}, Status: {Status}",
            integrationEvent.RideId,
            integrationEvent.Status);
    }

    public async Task HandleAsync(RideCanceledIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(RideHubGroups.Ride(integrationEvent.RideId))
            .SendAsync("RideCanceled", integrationEvent, cancellationToken);

        await _hubContext.Clients.Group(RideHubGroups.Rider(integrationEvent.RiderAccountId))
            .SendAsync("RideCanceled", integrationEvent, cancellationToken);

        if (integrationEvent.DriverAccountId.HasValue)
        {
            await _hubContext.Clients.Group(RideHubGroups.Driver(integrationEvent.DriverAccountId.Value))
                .SendAsync("RideCanceled", integrationEvent, cancellationToken);
        }

        await NotifyRiderIfOfflineAsync(
            integrationEvent.RiderAccountId,
            new NotificationMessage(
                "Corrida cancelada",
                integrationEvent.Reason,
                new Dictionary<string, string>
                {
                    ["type"] = "ride_canceled",
                    ["rideId"] = integrationEvent.RideId.ToString("D"),
                    ["reason"] = integrationEvent.Reason,
                    ["canceledAt"] = integrationEvent.CanceledAt.ToString("O")
                }),
            cancellationToken);

        _logger.LogInformation(
            "Evento RideCanceled enviado em tempo real. RideId: {RideId}",
            integrationEvent.RideId);
    }

    public async Task HandleAsync(RideExpiredIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(RideHubGroups.Ride(integrationEvent.RideId))
            .SendAsync("RideExpired", integrationEvent, cancellationToken);

        await _hubContext.Clients.Group(RideHubGroups.Rider(integrationEvent.RiderAccountId))
            .SendAsync("RideExpired", integrationEvent, cancellationToken);

        await NotifyRiderIfOfflineAsync(
            integrationEvent.RiderAccountId,
            new NotificationMessage(
                "Corrida expirada",
                integrationEvent.Reason,
                new Dictionary<string, string>
                {
                    ["type"] = "ride_expired",
                    ["rideId"] = integrationEvent.RideId.ToString("D"),
                    ["reason"] = integrationEvent.Reason,
                    ["expiredAt"] = integrationEvent.ExpiredAt.ToString("O")
                }),
            cancellationToken);

        _logger.LogInformation("Evento RideExpired enviado em tempo real. RideId: {RideId}", integrationEvent.RideId);
    }

    private Task NotifyRiderIfOfflineAsync(Guid riderAccountId, NotificationMessage message, CancellationToken cancellationToken)
    {
        if (_connectionTracker.IsConnected(riderAccountId))
        {
            return Task.CompletedTask;
        }

        return _notificationService.SendToAccountAsync(riderAccountId, message, cancellationToken);
    }
}
