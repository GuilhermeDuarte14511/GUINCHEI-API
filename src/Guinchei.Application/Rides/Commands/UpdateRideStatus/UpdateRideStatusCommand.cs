using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Commands.UpdateRideStatus;

public sealed record UpdateRideStatusCommand(
    Guid RideId,
    RideStatus TargetStatus,
    Guid? ActorAccountId,
    string? Reason,
    long? FinalPriceCents);

