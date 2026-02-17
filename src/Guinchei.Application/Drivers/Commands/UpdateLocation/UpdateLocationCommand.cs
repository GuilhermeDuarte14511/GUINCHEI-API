namespace Guinchei.Application.Drivers.Commands.UpdateLocation;

public sealed record UpdateLocationCommand(
    Guid DriverAccountId,
    double Latitude,
    double Longitude);

