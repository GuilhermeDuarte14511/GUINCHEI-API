namespace Guinchei.Application.Common.Interfaces;

public interface IRideMetrics
{
    void IncrementRideCreated(Guid rideId, Guid riderAccountId);

    void IncrementRideAccepted(Guid rideId, Guid driverAccountId);

    void IncrementRideExpired(Guid rideId);
}
