using Guinchei.Domain.Rides;

namespace Guinchei.Api.Contracts.Rides;

public sealed record UpdateRideStatusRequest(
    RideStatus Status,
    string? Reason,
    long? FinalPriceCents);
