namespace Guinchei.Application.Common.Models;

public sealed record FindNearestDriversRequest(
    NetTopologySuite.Geometries.Point OriginPoint,
    double RadiusMeters,
    int Limit,
    Guid? TowServiceTypeId,
    IReadOnlyCollection<Guid>? ExcludedDriverAccountIds);

