namespace Guinchei.Api.Contracts.Auth;

public sealed record TokenResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    Guid AccountId,
    IReadOnlyCollection<string> Roles);
