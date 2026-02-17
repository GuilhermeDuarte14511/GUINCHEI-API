using Guinchei.Domain.Common;

namespace Guinchei.Domain.Rides.Events;

public sealed class RideCanceledDomainEvent : DomainEvent
{
    public RideCanceledDomainEvent(Guid rideId, Guid riderAccountId, Guid? canceledByAccountId, string reason)
    {
        RideId = rideId;
        RiderAccountId = riderAccountId;
        CanceledByAccountId = canceledByAccountId;
        Reason = reason;
    }

    public Guid RideId { get; }

    public Guid RiderAccountId { get; }

    public Guid? CanceledByAccountId { get; }

    public string Reason { get; }
}
