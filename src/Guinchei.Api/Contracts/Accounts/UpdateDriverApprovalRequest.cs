using Guinchei.Domain.Drivers;

namespace Guinchei.Api.Contracts.Accounts;

public sealed record UpdateDriverApprovalRequest(DriverApprovalStatus ApprovalStatus);
