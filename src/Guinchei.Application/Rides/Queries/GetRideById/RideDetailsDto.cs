using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Queries.GetRideById;

public sealed record RideDetailsDto(
    Guid Id,
    Guid RiderAccountId,
    Guid? DriverAccountId,
    RideStatus Status,
    decimal EstimatedDistanceKm,
    int EstimatedDurationMinutes,
    long EstimatedPriceCents,
    int PricingVersion,
    long? FinalPriceCents,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? AcceptedAt,
    DateTimeOffset? FinishedAt,
    string? CancellationReason,
    string PricingBreakdownJson);

