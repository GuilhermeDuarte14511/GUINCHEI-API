using Guinchei.Application.Common.Events;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Events;

public sealed record RideExpiredIntegrationEvent(
    Guid RideId,
    Guid RiderAccountId,
    string Reason,
    RideStatus Status,
    DateTimeOffset ExpiredAt,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
