using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Domain.Common.ValueObjects;

namespace Guinchei.Infrastructure.Services;

public sealed class HaversineRouteService : IRouteService
{
    private const decimal DistanceFactor = 1.25m;
    private const decimal AverageSpeedKmPerHour = 35m;

    public Task<RouteEstimate> EstimateRouteAsync(GeoPoint origin, GeoPoint destination, CancellationToken cancellationToken)
    {
        var estimate = RouteEstimate.FromGeoPoints(origin, destination, DistanceFactor, AverageSpeedKmPerHour);
        return Task.FromResult(estimate);
    }
}
