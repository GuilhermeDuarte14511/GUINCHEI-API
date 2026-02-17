using Guinchei.Domain.Common.ValueObjects;

namespace Guinchei.Application.Common.Models;

public sealed record RouteEstimate(decimal DistanceKm, int DurationMinutes)
{
    public static RouteEstimate FromGeoPoints(GeoPoint origin, GeoPoint destination, decimal distanceFactor, decimal averageSpeedKmPerHour)
    {
        var directDistanceKm = (decimal)origin.DistanceKmTo(destination);
        var adjustedDistanceKm = Math.Round(directDistanceKm * distanceFactor, 2, MidpointRounding.AwayFromZero);
        var durationHours = adjustedDistanceKm / averageSpeedKmPerHour;
        var durationMinutes = (int)Math.Ceiling(durationHours * 60);

        return new RouteEstimate(adjustedDistanceKm, Math.Max(durationMinutes, 1));
    }
}

