namespace Guinchei.Api.Contracts.Accounts;

public sealed record DriverApprovalResponse(
    Guid AccountId,
    string ApprovalStatus);
