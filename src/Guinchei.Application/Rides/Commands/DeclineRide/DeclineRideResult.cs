namespace Guinchei.Application.Rides.Commands.DeclineRide;

public sealed record DeclineRideResult(Guid RideId, Guid DriverAccountId, bool Declined);
