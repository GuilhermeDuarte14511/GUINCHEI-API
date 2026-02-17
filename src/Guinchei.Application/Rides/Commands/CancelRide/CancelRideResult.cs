using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Commands.CancelRide;

public sealed record CancelRideResult(Guid RideId, RideStatus Status, string Reason);

