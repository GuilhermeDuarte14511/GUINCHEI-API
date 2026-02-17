namespace Guinchei.Application.Common.Models;

public sealed record IssuedToken(string Token, DateTimeOffset ExpiresAtUtc);
