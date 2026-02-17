using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Infrastructure.Persistence.Seed;
using Guinchei.Infrastructure.Queries;
using Guinchei.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Guinchei.Integration.Tests;

public sealed class DriverGeoQueryTests
{
    [Fact]
    public async Task FindNearestDriversAsync_ShouldFilterByAvailabilityApprovalFreshnessAndServiceType()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();

            var now = DateTimeOffset.UtcNow;

            await using (var setupContext = new GuincheiDbContext(options))
            {
                var driverOne = await setupContext.Drivers.SingleAsync(entity => entity.AccountId == SeedConstants.DriverOneAccountId);
                var driverTwo = await setupContext.Drivers.SingleAsync(entity => entity.AccountId == SeedConstants.DriverTwoAccountId);

                driverOne.SetOnline(true, now);
                driverTwo.SetOnline(true, now);

                var locationOne = await setupContext.DriverLocations.SingleAsync(entity => entity.DriverAccountId == SeedConstants.DriverOneAccountId);
                var locationTwo = await setupContext.DriverLocations.SingleAsync(entity => entity.DriverAccountId == SeedConstants.DriverTwoAccountId);

                locationOne.UpdatePoint(new GeoPoint(-23.55052, -46.633308), now);
                locationTwo.UpdatePoint(new GeoPoint(-23.554500, -46.640000), now);

                await setupContext.SaveChangesAsync();
            }

            await using var context = new GuincheiDbContext(options);
            var query = new DriverGeoQuery(context);

            var origin = new Point(-46.633308, -23.55052) { SRID = 4326 };

            var leveDrivers = await query.FindNearestDriversAsync(
                origin,
                radiusMeters: 5000,
                limit: 10,
                towServiceTypeId: SeedConstants.TowServiceLeveId,
                excludedDriverAccountIds: null,
                cancellationToken: CancellationToken.None);

            leveDrivers.Should().ContainSingle();
            leveDrivers.Single().DriverAccountId.Should().Be(SeedConstants.DriverOneAccountId);

            var excludingDriverOne = await query.FindNearestDriversAsync(
                origin,
                radiusMeters: 5000,
                limit: 10,
                towServiceTypeId: null,
                excludedDriverAccountIds: [SeedConstants.DriverOneAccountId],
                cancellationToken: CancellationToken.None);

            excludingDriverOne.Should().ContainSingle();
            excludingDriverOne.Single().DriverAccountId.Should().Be(SeedConstants.DriverTwoAccountId);
        }
        catch (Exception exception) when (PostgisIntegrationTestHelper.IsDockerUnavailable(exception))
        {
            return;
        }
        finally
        {
            if (container is not null)
            {
                await container.DisposeAsync();
            }
        }
    }
}
