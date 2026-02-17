namespace Guinchei.Domain.Ratings;

public sealed class Rating
{
    public Guid Id { get; private set; }

    public Guid RideId { get; private set; }

    public Guid FromAccountId { get; private set; }

    public Guid ToAccountId { get; private set; }

    public int Score { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private Rating()
    {
    }

    public Rating(Guid id, Guid rideId, Guid fromAccountId, Guid toAccountId, int score, string? comment, DateTimeOffset createdAt)
    {
        if (score is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Score must be between 1 and 5.");
        }

        Id = id;
        RideId = rideId;
        FromAccountId = fromAccountId;
        ToAccountId = toAccountId;
        Score = score;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        CreatedAt = createdAt;
    }
}
