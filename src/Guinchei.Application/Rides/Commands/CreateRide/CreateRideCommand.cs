namespace Guinchei.Application.Rides.Commands.CreateRide;

public sealed record CreateRideCommand(
    Guid RiderAccountId,
    double OriginLatitude,
    double OriginLongitude,
    double DestinationLatitude,
    double DestinationLongitude,
    string ServiceTypeCode,
    string? RegionCode,
    decimal? SurgeMultiplier,
    IReadOnlyCollection<string>? ModifierCodes);

