namespace Guinchei.Domain.Rides;

public sealed class RideStatusHistory
{
    public Guid Id { get; private set; }

    public Guid RideId { get; private set; }

    public RideStatus Status { get; private set; }

    public string? Reason { get; private set; }

    public Guid? ChangedByAccountId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private RideStatusHistory()
    {
    }

    public RideStatusHistory(Guid id, Guid rideId, RideStatus status, string? reason, Guid? changedByAccountId, DateTimeOffset createdAt)
    {
        Id = id;
        RideId = rideId;
        Status = status;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        ChangedByAccountId = changedByAccountId;
        CreatedAt = createdAt;
    }
}
