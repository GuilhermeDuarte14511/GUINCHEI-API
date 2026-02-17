namespace Guinchei.Application.Accounts.Commands.RegisterRiderAccount;

public sealed record RegisterRiderAccountResult(
    Guid AccountId,
    string FullName,
    string Phone,
    string? Email,
    DateTimeOffset CreatedAt);
