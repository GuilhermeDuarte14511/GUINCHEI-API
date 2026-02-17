namespace Guinchei.Api.Contracts.Accounts;

public sealed record AccountDetailsResponse(
    Guid AccountId,
    string FullName,
    string Phone,
    string? Email,
    string AccountStatus,
    IReadOnlyCollection<string> Roles,
    bool HasRiderProfile,
    Guid? RiderDefaultRegionId,
    bool HasDriverProfile,
    string? DriverApprovalStatus,
    bool? DriverIsOnline,
    double? DriverServiceRadiusKm,
    decimal? DriverAvgRating,
    int? DriverRatingCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
