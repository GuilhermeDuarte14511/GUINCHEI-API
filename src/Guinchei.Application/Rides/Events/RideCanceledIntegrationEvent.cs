using Guinchei.Application.Common.Events;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Events;

public sealed record RideCanceledIntegrationEvent(
    Guid RideId,
    Guid RiderAccountId,
    Guid? DriverAccountId,
    Guid? CanceledByAccountId,
    string Reason,
    RideStatus Status,
    DateTimeOffset CanceledAt,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
