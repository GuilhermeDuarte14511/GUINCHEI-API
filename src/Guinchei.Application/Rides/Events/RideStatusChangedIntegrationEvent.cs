using Guinchei.Application.Common.Events;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Events;

public sealed record RideStatusChangedIntegrationEvent(
    Guid RideId,
    Guid RiderAccountId,
    Guid? DriverAccountId,
    RideStatus Status,
    string? Reason,
    long? FinalPriceCents,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
