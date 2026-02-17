namespace Guinchei.Api.Realtime;

public static class RideHubGroups
{
    public static string Ride(Guid rideId) => $"ride:{rideId:D}";

    public static string Driver(Guid driverAccountId) => $"driver:{driverAccountId:D}";

    public static string Rider(Guid riderAccountId) => $"rider:{riderAccountId:D}";
}
