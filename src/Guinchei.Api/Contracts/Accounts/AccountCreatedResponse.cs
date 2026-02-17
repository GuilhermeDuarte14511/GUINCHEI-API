namespace Guinchei.Api.Contracts.Accounts;

public sealed record AccountCreatedResponse(
    Guid AccountId,
    string FullName,
    string Phone,
    string? Email,
    IReadOnlyCollection<string> Roles,
    string? DriverApprovalStatus,
    DateTimeOffset CreatedAt);
