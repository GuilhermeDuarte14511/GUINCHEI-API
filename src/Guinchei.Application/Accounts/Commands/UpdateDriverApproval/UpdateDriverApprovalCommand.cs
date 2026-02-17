using Guinchei.Domain.Drivers;

namespace Guinchei.Application.Accounts.Commands.UpdateDriverApproval;

public sealed record UpdateDriverApprovalCommand(
    Guid AccountId,
    DriverApprovalStatus ApprovalStatus,
    Guid UpdatedByAccountId);
