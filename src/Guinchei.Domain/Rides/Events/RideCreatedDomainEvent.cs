using Guinchei.Domain.Common;

namespace Guinchei.Domain.Rides.Events;

public sealed class RideCreatedDomainEvent : DomainEvent
{
    public RideCreatedDomainEvent(Guid rideId, Guid riderAccountId)
    {
        RideId = rideId;
        RiderAccountId = riderAccountId;
    }

    public Guid RideId { get; }

    public Guid RiderAccountId { get; }
}
