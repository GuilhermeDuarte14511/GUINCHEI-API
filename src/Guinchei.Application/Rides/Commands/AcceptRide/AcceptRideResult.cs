namespace Guinchei.Application.Rides.Commands.AcceptRide;

public sealed record AcceptRideResult(Guid RideId, Guid DriverAccountId, bool Accepted);

