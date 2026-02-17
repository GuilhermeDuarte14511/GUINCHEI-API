namespace Guinchei.Application.Accounts.Commands.RegisterAdminAccount;

public sealed record RegisterAdminAccountCommand(
    string FullName,
    string Phone,
    string? Email);
