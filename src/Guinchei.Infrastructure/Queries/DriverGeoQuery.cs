using Dapper;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Domain.Drivers;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Guinchei.Infrastructure.Queries;

public sealed class DriverGeoQuery : IDriverGeoQuery
{
    private readonly GuincheiDbContext _dbContext;

    public DriverGeoQuery(GuincheiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<NearbyDriverCandidate>> FindNearestDriversAsync(
        Point originPoint,
        double radiusMeters,
        int limit,
        Guid? towServiceTypeId,
        IReadOnlyCollection<Guid>? excludedDriverAccountIds,
        CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT
    ranked.driver_account_id AS DriverAccountId,
    ranked.distance_meters AS DistanceMeters
FROM (
    SELECT DISTINCT ON (dl.driver_account_id)
        dl.driver_account_id,
        ST_Distance(
            dl.last_point,
            ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography
        ) AS distance_meters
    FROM drivers d
    INNER JOIN driver_locations dl ON dl.driver_account_id = d.account_id
    INNER JOIN driver_vehicles dv ON dv.driver_account_id = d.account_id
    WHERE d.is_online = true
      AND d.approval_status = @ApprovedStatus
      AND dl.last_seen_at >= now() - interval '2 minutes'
      AND dv.is_primary = true
      AND (@TowServiceTypeId IS NULL OR dv.tow_service_type_id = @TowServiceTypeId)
      AND (COALESCE(array_length(@ExcludedDriverIds, 1), 0) = 0 OR d.account_id <> ALL(@ExcludedDriverIds))
      AND ST_DWithin(
            dl.last_point,
            ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography,
            LEAST(@RadiusMeters, d.service_radius_km * 1000)
      )
    ORDER BY dl.driver_account_id, distance_meters ASC
) ranked
ORDER BY ranked.distance_meters ASC
LIMIT @Limit;";

        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        var candidates = await connection.QueryAsync<NearbyDriverCandidate>(
            new CommandDefinition(
                sql,
                new
                {
                    Latitude = originPoint.Y,
                    Longitude = originPoint.X,
                    TowServiceTypeId = towServiceTypeId,
                    ExcludedDriverIds = excludedDriverAccountIds?.ToArray() ?? Array.Empty<Guid>(),
                    RadiusMeters = radiusMeters,
                    Limit = limit,
                    ApprovedStatus = (int)DriverApprovalStatus.Approved
                },
                cancellationToken: cancellationToken));

        return candidates.ToArray();
    }
}
