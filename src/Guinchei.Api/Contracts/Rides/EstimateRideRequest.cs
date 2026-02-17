namespace Guinchei.Api.Contracts.Rides;

public sealed record EstimateRideRequest(
    double OriginLatitude,
    double OriginLongitude,
    double DestinationLatitude,
    double DestinationLongitude,
    string ServiceTypeCode,
    string? RegionCode,
    decimal? SurgeMultiplier,
    IReadOnlyCollection<string>? ModifierCodes);
