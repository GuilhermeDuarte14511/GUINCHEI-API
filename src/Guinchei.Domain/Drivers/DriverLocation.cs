using Guinchei.Domain.Common.ValueObjects;
using NetTopologySuite.Geometries;

namespace Guinchei.Domain.Drivers;

public sealed class DriverLocation
{
    public Guid DriverAccountId { get; private set; }

    public Point LastPoint { get; private set; } = default!;

    public DateTimeOffset LastSeenAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private DriverLocation()
    {
    }

    public DriverLocation(Guid driverAccountId, GeoPoint point, DateTimeOffset now)
    {
        DriverAccountId = driverAccountId;
        LastPoint = point.ToPoint();
        LastSeenAt = now;
        UpdatedAt = now;
    }

    public void UpdatePoint(GeoPoint point, DateTimeOffset now)
    {
        LastPoint = point.ToPoint();
        LastSeenAt = now;
        UpdatedAt = now;
    }
}
