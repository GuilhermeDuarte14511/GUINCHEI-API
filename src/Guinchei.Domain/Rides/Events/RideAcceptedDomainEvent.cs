using Guinchei.Domain.Common;

namespace Guinchei.Domain.Rides.Events;

public sealed class RideAcceptedDomainEvent : DomainEvent
{
    public RideAcceptedDomainEvent(Guid rideId, Guid riderAccountId, Guid driverAccountId)
    {
        RideId = rideId;
        RiderAccountId = riderAccountId;
        DriverAccountId = driverAccountId;
    }

    public Guid RideId { get; }

    public Guid RiderAccountId { get; }

    public Guid DriverAccountId { get; }
}
