using Guinchei.Domain.Drivers;

namespace Guinchei.Application.Accounts.Commands.RegisterDriverAccount;

public sealed record RegisterDriverAccountResult(
    Guid AccountId,
    string FullName,
    string Phone,
    string? Email,
    DriverApprovalStatus DriverApprovalStatus,
    DateTimeOffset CreatedAt);
