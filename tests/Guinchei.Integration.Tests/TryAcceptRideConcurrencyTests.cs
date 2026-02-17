using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Rides;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Infrastructure.Persistence.Seed;
using Guinchei.Infrastructure.Repositories;
using Guinchei.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Integration.Tests;

public sealed class TryAcceptRideConcurrencyTests
{
    [Fact]
    public async Task TryAcceptRideAsync_ShouldAllowOnlyOneDriver_WhenConcurrentRequestsOccur()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();

            await using (var setupContext = new GuincheiDbContext(options))
            {
                var now = DateTimeOffset.UtcNow;
                var ride = Ride.Create(
                    Guid.NewGuid(),
                    SeedConstants.RiderAccountId,
                    SeedConstants.TowServiceLeveId,
                    SeedConstants.DefaultRegionId,
                    new GeoPoint(-23.5505, -46.6333),
                    new GeoPoint(-23.5609, -46.6551),
                    11.7m,
                    25,
                    58_000,
                    1,
                    "{}",
                    now);

                ride.StartDispatch(now.AddSeconds(1));
                ride.SetAwaitingDriverAccept(now.AddSeconds(2));

                await setupContext.Rides.AddAsync(ride);
                await setupContext.SaveChangesAsync();
            }

            bool acceptByDriverOne;
            bool acceptByDriverTwo;
            var rideId = await ReadLatestRideIdAsync(options);

            await using (var dbContextOne = new GuincheiDbContext(options))
            await using (var dbContextTwo = new GuincheiDbContext(options))
            {
                var repositoryOne = new RideRepository(dbContextOne);
                var repositoryTwo = new RideRepository(dbContextTwo);

                var acceptOneTask = Task.Run(
                    () => repositoryOne.TryAcceptRideAsync(rideId, SeedConstants.DriverOneAccountId, CancellationToken.None));
                var acceptTwoTask = Task.Run(
                    () => repositoryTwo.TryAcceptRideAsync(rideId, SeedConstants.DriverTwoAccountId, CancellationToken.None));

                await Task.WhenAll(acceptOneTask, acceptTwoTask);
                acceptByDriverOne = await acceptOneTask;
                acceptByDriverTwo = await acceptTwoTask;
            }

            (acceptByDriverOne ^ acceptByDriverTwo).Should().BeTrue("apenas um motorista pode aceitar a corrida");

            await using var assertionContext = new GuincheiDbContext(options);
            var persistedRide = await assertionContext.Rides.SingleAsync(entity => entity.Id == rideId);
            persistedRide.Status.Should().Be(RideStatus.Accepted);
            persistedRide.DriverAccountId.Should().NotBeNull();
            new[] { SeedConstants.DriverOneAccountId, SeedConstants.DriverTwoAccountId }
                .Should()
                .Contain(persistedRide.DriverAccountId!.Value);

            var acceptedHistoryCount = await assertionContext.RideStatusHistories
                .CountAsync(entity => entity.RideId == rideId && entity.Status == RideStatus.Accepted);

            acceptedHistoryCount.Should().Be(1);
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

    private static async Task<Guid> ReadLatestRideIdAsync(DbContextOptions<GuincheiDbContext> options)
    {
        await using var context = new GuincheiDbContext(options);
        var ride = await context.Rides.OrderByDescending(entity => entity.CreatedAt).FirstAsync();
        return ride.Id;
    }
}
