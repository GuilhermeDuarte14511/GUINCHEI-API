namespace Guinchei.Application.Rides.Commands.EstimateRide;

public sealed record EstimateRideCommand(
    double OriginLatitude,
    double OriginLongitude,
    double DestinationLatitude,
    double DestinationLongitude,
    string ServiceTypeCode,
    string? RegionCode,
    decimal? SurgeMultiplier,
    IReadOnlyCollection<string>? ModifierCodes);

