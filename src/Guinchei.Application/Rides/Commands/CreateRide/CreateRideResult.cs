using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Commands.CreateRide;

public sealed record CreateRideResult(
    Guid RideId,
    RideStatus Status,
    long EstimatedPriceCents,
    int CandidateCount);

