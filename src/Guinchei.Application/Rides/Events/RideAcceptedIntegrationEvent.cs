using Guinchei.Application.Common.Events;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Events;

public sealed record RideAcceptedIntegrationEvent(
    Guid RideId,
    Guid RiderAccountId,
    Guid DriverAccountId,
    RideStatus Status,
    DateTimeOffset AcceptedAt,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
