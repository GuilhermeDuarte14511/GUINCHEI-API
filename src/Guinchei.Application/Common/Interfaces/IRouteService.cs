using Guinchei.Application.Common.Models;
using Guinchei.Domain.Common.ValueObjects;

namespace Guinchei.Application.Common.Interfaces;

public interface IRouteService
{
    Task<RouteEstimate> EstimateRouteAsync(GeoPoint origin, GeoPoint destination, CancellationToken cancellationToken);
}

