namespace Guinchei.Application.Ratings.Commands.CreateRating;

public sealed record CreateRatingCommand(
    Guid RideId,
    Guid FromAccountId,
    Guid ToAccountId,
    int Score,
    string? Comment);

