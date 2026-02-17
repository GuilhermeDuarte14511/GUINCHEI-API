namespace Guinchei.Application.Accounts.Commands.RegisterRiderAccount;

public sealed record RegisterRiderAccountCommand(
    string FullName,
    string Phone,
    string? Email,
    Guid? DefaultRegionId);
