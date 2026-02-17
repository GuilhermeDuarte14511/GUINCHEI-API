using Guinchei.Domain.Drivers;
using Guinchei.Domain.Identity;

namespace Guinchei.Application.Accounts.Queries.GetAccountById;

public sealed record AccountDetailsDto(
    Guid AccountId,
    string FullName,
    string Phone,
    string? Email,
    AccountStatus AccountStatus,
    IReadOnlyCollection<string> Roles,
    bool HasRiderProfile,
    Guid? RiderDefaultRegionId,
    bool HasDriverProfile,
    DriverApprovalStatus? DriverApprovalStatus,
    bool? DriverIsOnline,
    double? DriverServiceRadiusKm,
    decimal? DriverAvgRating,
    int? DriverRatingCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
