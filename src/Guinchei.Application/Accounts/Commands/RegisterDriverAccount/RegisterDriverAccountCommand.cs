namespace Guinchei.Application.Accounts.Commands.RegisterDriverAccount;

public sealed record RegisterDriverAccountCommand(
    string FullName,
    string Phone,
    string? Email,
    double ServiceRadiusKm,
    Guid? VehicleTowServiceTypeId,
    string? VehiclePlate,
    string? VehicleModel,
    bool VehicleIsPrimary,
    double? InitialLatitude,
    double? InitialLongitude);
