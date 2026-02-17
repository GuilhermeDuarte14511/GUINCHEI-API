namespace Guinchei.Application.Rides.Commands.AcceptRide;

public sealed record AcceptRideCommand(Guid RideId, Guid DriverAccountId);

