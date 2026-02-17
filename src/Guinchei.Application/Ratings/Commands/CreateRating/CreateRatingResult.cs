namespace Guinchei.Application.Ratings.Commands.CreateRating;

public sealed record CreateRatingResult(Guid RatingId, Guid RideId, Guid ToAccountId, int Score);

