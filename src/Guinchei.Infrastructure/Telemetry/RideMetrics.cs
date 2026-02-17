using System.Diagnostics.Metrics;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Telemetry;

namespace Guinchei.Infrastructure.Telemetry;

public sealed class RideMetrics : IRideMetrics
{
    private readonly Counter<long> _ridesAcceptedCounter;
    private readonly Counter<long> _ridesCreatedCounter;
    private readonly Counter<long> _ridesExpiredCounter;

    public RideMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(TelemetryMeters.Rides);
        _ridesCreatedCounter = meter.CreateCounter<long>("rides.created");
        _ridesAcceptedCounter = meter.CreateCounter<long>("rides.accepted");
        _ridesExpiredCounter = meter.CreateCounter<long>("rides.expired");
    }

    public void IncrementRideCreated(Guid rideId, Guid riderAccountId)
    {
        _ridesCreatedCounter.Add(1,
            new KeyValuePair<string, object?>("ride.id", rideId.ToString()),
            new KeyValuePair<string, object?>("rider.account_id", riderAccountId.ToString()));
    }

    public void IncrementRideAccepted(Guid rideId, Guid driverAccountId)
    {
        _ridesAcceptedCounter.Add(1,
            new KeyValuePair<string, object?>("ride.id", rideId.ToString()),
            new KeyValuePair<string, object?>("driver.account_id", driverAccountId.ToString()));
    }

    public void IncrementRideExpired(Guid rideId)
    {
        _ridesExpiredCounter.Add(1,
            new KeyValuePair<string, object?>("ride.id", rideId.ToString()));
    }
}
