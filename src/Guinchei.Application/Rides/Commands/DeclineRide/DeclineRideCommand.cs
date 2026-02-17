namespace Guinchei.Application.Rides.Commands.DeclineRide;

public sealed record DeclineRideCommand(
    Guid RideId,
    Guid DriverAccountId,
    string? Reason);
