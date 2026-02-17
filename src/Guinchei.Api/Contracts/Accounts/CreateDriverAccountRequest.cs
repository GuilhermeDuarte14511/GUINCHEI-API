namespace Guinchei.Api.Contracts.Accounts;

public sealed record CreateDriverAccountRequest(
    string FullName,
    string Phone,
    string? Email,
    double ServiceRadiusKm,
    CreateDriverVehicleRequest? Vehicle,
    double? InitialLatitude,
    double? InitialLongitude);

public sealed record CreateDriverVehicleRequest(
    Guid TowServiceTypeId,
    string Plate,
    string Model,
    bool IsPrimary);
