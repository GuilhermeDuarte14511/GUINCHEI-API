using Guinchei.Domain.Drivers;

namespace Guinchei.Application.Accounts.Commands.UpdateDriverApproval;

public sealed record UpdateDriverApprovalResult(
    Guid AccountId,
    DriverApprovalStatus ApprovalStatus);
