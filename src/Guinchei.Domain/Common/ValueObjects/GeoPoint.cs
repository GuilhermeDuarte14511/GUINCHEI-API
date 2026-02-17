using NetTopologySuite.Geometries;

namespace Guinchei.Domain.Common.ValueObjects;

public readonly record struct GeoPoint
{
    private const double EarthRadiusKm = 6371d;

    public GeoPoint(double latitude, double longitude)
    {
        if (latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");
        }

        Latitude = latitude;
        Longitude = longitude;
    }

    public double Latitude { get; }

    public double Longitude { get; }

    public Point ToPoint()
    {
        return new Point(Longitude, Latitude)
        {
            SRID = 4326
        };
    }

    public static GeoPoint FromPoint(Point point)
    {
        return new GeoPoint(point.Y, point.X);
    }

    public double DistanceKmTo(GeoPoint destination)
    {
        var latitudeDelta = ToRadians(destination.Latitude - Latitude);
        var longitudeDelta = ToRadians(destination.Longitude - Longitude);
        var sourceLatitude = ToRadians(Latitude);
        var destinationLatitude = ToRadians(destination.Latitude);

        var haversine = Math.Pow(Math.Sin(latitudeDelta / 2), 2) +
                        Math.Cos(sourceLatitude) * Math.Cos(destinationLatitude) * Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        var angle = 2 * Math.Atan2(Math.Sqrt(haversine), Math.Sqrt(1 - haversine));
        return EarthRadiusKm * angle;
    }

    private static double ToRadians(double angle) => angle * Math.PI / 180d;
}
