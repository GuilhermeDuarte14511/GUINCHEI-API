using Guinchei.Application.Common.Models;
using NetTopologySuite.Geometries;

namespace Guinchei.Application.Common.Interfaces;

public interface IDriverGeoQuery
{
    Task<IReadOnlyCollection<NearbyDriverCandidate>> FindNearestDriversAsync(
        Point originPoint,
        double radiusMeters,
        int limit,
        Guid? towServiceTypeId,
        IReadOnlyCollection<Guid>? excludedDriverAccountIds,
        CancellationToken cancellationToken);
}

