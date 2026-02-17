namespace Guinchei.Application.Rides.Commands.CancelRide;

public sealed record CancelRideCommand(Guid RideId, string Reason, Guid? ByAccountId);

