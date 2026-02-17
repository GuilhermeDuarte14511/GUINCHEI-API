namespace Guinchei.Application.Accounts.Commands.RegisterAdminAccount;

public sealed record RegisterAdminAccountResult(
    Guid AccountId,
    string FullName,
    string Phone,
    string? Email,
    DateTimeOffset CreatedAt);
