using Guinchei.Application.Common.Events;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Events;

public sealed record RideCreatedIntegrationEvent(
    Guid RideId,
    Guid RiderAccountId,
    RideStatus Status,
    decimal EstimatedDistanceKm,
    int EstimatedDurationMinutes,
    long EstimatedPriceCents,
    int PricingVersion,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
