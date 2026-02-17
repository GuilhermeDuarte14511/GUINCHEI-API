using Guinchei.Application.Common.Events;

namespace Guinchei.Application.Rides.Events;

public sealed record RideOfferedIntegrationEvent(
    Guid RideId,
    Guid DispatchId,
    int AttemptNumber,
    double RadiusMeters,
    Guid RiderAccountId,
    Guid DriverAccountId,
    double DistanceMeters,
    long EstimatedPriceCents,
    DateTimeOffset ExpiresAt,
    string Origin,
    string Destination,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
