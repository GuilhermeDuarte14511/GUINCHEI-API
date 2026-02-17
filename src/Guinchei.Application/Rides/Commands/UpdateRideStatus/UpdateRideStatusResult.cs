using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Commands.UpdateRideStatus;

public sealed record UpdateRideStatusResult(Guid RideId, RideStatus Status);

