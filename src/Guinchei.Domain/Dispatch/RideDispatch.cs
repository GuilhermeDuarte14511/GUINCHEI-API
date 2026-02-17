namespace Guinchei.Domain.Dispatch;

public sealed class RideDispatch
{
    public Guid Id { get; private set; }

    public Guid RideId { get; private set; }

    public int AttemptNumber { get; private set; }

    public double RadiusMeters { get; private set; }

    public bool IsCompleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    private RideDispatch()
    {
    }

    public RideDispatch(Guid id, Guid rideId, int attemptNumber, double radiusMeters, DateTimeOffset createdAt)
    {
        if (attemptNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptNumber));
        }

        if (radiusMeters <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radiusMeters));
        }

        Id = id;
        RideId = rideId;
        AttemptNumber = attemptNumber;
        RadiusMeters = radiusMeters;
        CreatedAt = createdAt;
    }

    public void MarkCompleted(DateTimeOffset now)
    {
        IsCompleted = true;
        CompletedAt = now;
    }
}
