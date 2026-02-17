using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Application.Rides.Events;
using Microsoft.Extensions.Logging;

namespace Guinchei.Infrastructure.Eventing;

public sealed class PushNotificationEventHandler :
    IEventHandler<RideOfferedIntegrationEvent>,
    IEventHandler<RideExpiredIntegrationEvent>
{
    private readonly ILogger<PushNotificationEventHandler> _logger;
    private readonly INotificationService _notificationService;

    public PushNotificationEventHandler(
        ILogger<PushNotificationEventHandler> logger,
        INotificationService notificationService)
    {
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task HandleAsync(RideOfferedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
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
            "RideOffered enviado via push. RideId: {RideId}, DriverAccountId: {DriverAccountId}, Attempt: {AttemptNumber}",
            integrationEvent.RideId,
            integrationEvent.DriverAccountId,
            integrationEvent.AttemptNumber);
    }

    public async Task HandleAsync(RideExpiredIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var notification = new NotificationMessage(
            "Corrida expirada",
            integrationEvent.Reason,
            new Dictionary<string, string>
            {
                ["type"] = "ride_expired",
                ["rideId"] = integrationEvent.RideId.ToString("D"),
                ["reason"] = integrationEvent.Reason,
                ["expiredAt"] = integrationEvent.ExpiredAt.ToString("O")
            });

        await _notificationService.SendToAccountAsync(integrationEvent.RiderAccountId, notification, cancellationToken);

        _logger.LogInformation(
            "RideExpired enviado via push. RideId: {RideId}, RiderAccountId: {RiderAccountId}",
            integrationEvent.RideId,
            integrationEvent.RiderAccountId);
    }
}
