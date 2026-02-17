namespace Guinchei.Domain.Dispatch;

public sealed class RideDispatchTarget
{
    public Guid Id { get; private set; }

    public Guid RideId { get; private set; }

    public Guid RideDispatchId { get; private set; }

    public Guid DriverAccountId { get; private set; }

    public double DistanceMeters { get; private set; }

    public RideDispatchTargetStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? RespondedAt { get; private set; }

    private RideDispatchTarget()
    {
    }

    public RideDispatchTarget(
        Guid id,
        Guid rideId,
        Guid rideDispatchId,
        Guid driverAccountId,
        double distanceMeters,
        DateTimeOffset createdAt)
    {
        if (rideId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(nameof(rideId));
        }

        if (distanceMeters < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distanceMeters));
        }

        Id = id;
        RideId = rideId;
        RideDispatchId = rideDispatchId;
        DriverAccountId = driverAccountId;
        DistanceMeters = distanceMeters;
        Status = RideDispatchTargetStatus.Pending;
        CreatedAt = createdAt;
    }

    public void MarkAccepted(DateTimeOffset now)
    {
        Status = RideDispatchTargetStatus.Accepted;
        RespondedAt = now;
    }

    public void MarkRejected(DateTimeOffset now)
    {
        Status = RideDispatchTargetStatus.Rejected;
        RespondedAt = now;
    }

    public void MarkTimeout(DateTimeOffset now)
    {
        Status = RideDispatchTargetStatus.Timeout;
        RespondedAt = now;
    }

    public void MarkSkipped(DateTimeOffset now)
    {
        Status = RideDispatchTargetStatus.Skipped;
        RespondedAt = now;
    }
}
