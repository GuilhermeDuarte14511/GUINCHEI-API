namespace Guinchei.Domain.Rides;

public enum RideStatus
{
    Created = 1,
    Dispatching = 2,
    AwaitingDriverAccept = 3,
    Accepted = 4,
    OnTheWay = 5,
    Arrived = 6,
    InService = 7,
    Finished = 8,
    Canceled = 9,
    Expired = 10
}
