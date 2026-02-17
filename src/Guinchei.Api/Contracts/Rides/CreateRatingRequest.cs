namespace Guinchei.Api.Contracts.Rides;

public sealed record CreateRatingRequest(Guid ToAccountId, int Score, string? Comment);
