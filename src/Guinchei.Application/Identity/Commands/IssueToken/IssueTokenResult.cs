namespace Guinchei.Application.Identity.Commands.IssueToken;

public sealed record IssueTokenResult(
    bool Succeeded,
    IssueTokenFailureReason FailureReason,
    string? AccessToken,
    DateTimeOffset? ExpiresAtUtc,
    Guid? AccountId,
    IReadOnlyCollection<string> Roles);
