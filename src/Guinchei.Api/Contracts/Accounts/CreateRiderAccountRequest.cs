namespace Guinchei.Api.Contracts.Accounts;

public sealed record CreateRiderAccountRequest(
    string FullName,
    string Phone,
    string? Email,
    Guid? DefaultRegionId);
