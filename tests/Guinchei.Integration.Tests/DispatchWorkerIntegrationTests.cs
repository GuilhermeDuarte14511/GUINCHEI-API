using DotNet.Testcontainers.Containers;
using Guinchei.Application.Common.Events;
using FluentAssertions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Dispatch;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Rides;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Infrastructure.Persistence.Seed;
using Guinchei.Infrastructure.Queries;
using Guinchei.Infrastructure.Repositories;
using Guinchei.Infrastructure.Services;
using Guinchei.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Guinchei.Integration.Tests;

public sealed class DispatchWorkerIntegrationTests
{
    [Fact]
    public async Task ProcessTimedOutRidesAsync_ShouldRetryWithBackoffAndAvoidReNotifyingDrivers()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();

            var now = DateTimeOffset.UtcNow;
            var rideId = Guid.NewGuid();
            var dispatchId = Guid.NewGuid();

            await using (var setupContext = new GuincheiDbContext(options))
            {
                await PrepareDriversAsync(setupContext, now);

                await setupContext.DriverVehicles.AddAsync(
                    new DriverVehicle(
                        Guid.NewGuid(),
                        SeedConstants.DriverTwoAccountId,
                        SeedConstants.TowServiceLeveId,
                        "ZZZ9Z99",
                        "Backup Leve",
                        true,
                        now));

                var ride = Ride.Create(
                    rideId,
                    SeedConstants.RiderAccountId,
                    SeedConstants.TowServiceLeveId,
                    SeedConstants.DefaultRegionId,
                    new GeoPoint(-23.55052, -46.633308),
                    new GeoPoint(-23.56288, -46.65432),
                    10m,
                    20,
                    60_000,
                    1,
                    "{\"frozen\":true}",
                    now.AddMinutes(-10));

                ride.StartDispatch(now.AddMinutes(-9));
                ride.SetAwaitingDriverAccept(now.AddMinutes(-8));

                await setupContext.Rides.AddAsync(ride);

                await setupContext.RideDispatches.AddAsync(
                    new RideDispatch(dispatchId, rideId, 1, 5_000, now.AddMinutes(-2)));

                await setupContext.RideDispatchTargets.AddAsync(
                    new RideDispatchTarget(
                        Guid.NewGuid(),
                        rideId,
                        dispatchId,
                        SeedConstants.DriverOneAccountId,
                        1_000,
                        now.AddMinutes(-2)));

                await setupContext.SaveChangesAsync();
            }

            var dateTimeProvider = new FixedDateTimeProvider(now);
            var metrics = new TestRideMetrics();

            await using (var commandContext = new GuincheiDbContext(options))
            await using (var queryContext = new GuincheiDbContext(options))
            {
                var repository = new RideRepository(commandContext);
                var geoQuery = new DriverGeoQuery(queryContext);
                var unitOfWork = new EfUnitOfWork(commandContext);

                var orchestrator = new DispatchOrchestrator(
                    dateTimeProvider,
                    geoQuery,
                    Options.Create(new DispatchOptions
                    {
                        CandidateLimit = 10,
                        AwaitingAcceptTimeoutSeconds = 30,
                        AttemptTimeoutBackoffMultiplier = 1.5m,
                        WorkerBatchSize = 100,
                        MaxAttempts = 3,
                        AttemptRadiiMeters = [5000, 8000, 12000],
                        WorkerPollSeconds = 5
                    }),
                    new NoOpEventPublisher(),
                    NullLogger<DispatchOrchestrator>.Instance,
                    metrics,
                    repository,
                    unitOfWork);

                var processed = await orchestrator.ProcessTimedOutRidesAsync(CancellationToken.None);
                processed.Should().Be(1);
            }

            await using var assertionContext = new GuincheiDbContext(options);
            var dispatches = await assertionContext.RideDispatches
                .Where(entity => entity.RideId == rideId)
                .OrderBy(entity => entity.AttemptNumber)
                .ToArrayAsync();

            dispatches.Should().HaveCount(2);
            dispatches[1].AttemptNumber.Should().Be(2);
            dispatches[1].RadiusMeters.Should().Be(8_000);

            var firstAttemptTargets = await assertionContext.RideDispatchTargets
                .Join(
                    assertionContext.RideDispatches,
                    target => target.RideDispatchId,
                    dispatch => dispatch.Id,
                    (target, dispatch) => new { target, dispatch })
                .Where(entity => entity.dispatch.RideId == rideId && entity.dispatch.AttemptNumber == 1)
                .Select(entity => entity.target)
                .ToArrayAsync();

            firstAttemptTargets.Should().ContainSingle();
            firstAttemptTargets[0].Status.Should().Be(RideDispatchTargetStatus.Timeout);

            var secondAttemptTargets = await assertionContext.RideDispatchTargets
                .Join(
                    assertionContext.RideDispatches,
                    target => target.RideDispatchId,
                    dispatch => dispatch.Id,
                    (target, dispatch) => new { target, dispatch })
                .Where(entity => entity.dispatch.RideId == rideId && entity.dispatch.AttemptNumber == 2)
                .Select(entity => entity.target)
                .ToArrayAsync();

            secondAttemptTargets.Should().ContainSingle();
            secondAttemptTargets[0].DriverAccountId.Should().Be(SeedConstants.DriverTwoAccountId);

            metrics.ExpiredCount.Should().Be(0);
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

    [Fact]
    public async Task ProcessTimedOutRidesAsync_ShouldExpireRideAfterMaxAttempts()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();

            var now = DateTimeOffset.UtcNow;
            var rideId = Guid.NewGuid();
            var dispatchId = Guid.NewGuid();

            await using (var setupContext = new GuincheiDbContext(options))
            {
                await PrepareDriversAsync(setupContext, now);

                var ride = Ride.Create(
                    rideId,
                    SeedConstants.RiderAccountId,
                    SeedConstants.TowServiceLeveId,
                    SeedConstants.DefaultRegionId,
                    new GeoPoint(-23.55052, -46.633308),
                    new GeoPoint(-23.56288, -46.65432),
                    10m,
                    20,
                    60_000,
                    1,
                    "{\"frozen\":true}",
                    now.AddMinutes(-10));

                ride.StartDispatch(now.AddMinutes(-9));
                ride.SetAwaitingDriverAccept(now.AddMinutes(-8));

                await setupContext.Rides.AddAsync(ride);

                await setupContext.RideDispatches.AddAsync(
                    new RideDispatch(dispatchId, rideId, 3, 12_000, now.AddMinutes(-3)));

                await setupContext.RideDispatchTargets.AddAsync(
                    new RideDispatchTarget(
                        Guid.NewGuid(),
                        rideId,
                        dispatchId,
                        SeedConstants.DriverOneAccountId,
                        500,
                        now.AddMinutes(-3)));

                await setupContext.SaveChangesAsync();
            }

            var dateTimeProvider = new FixedDateTimeProvider(now);
            var metrics = new TestRideMetrics();

            await using (var commandContext = new GuincheiDbContext(options))
            await using (var queryContext = new GuincheiDbContext(options))
            {
                var repository = new RideRepository(commandContext);
                var geoQuery = new DriverGeoQuery(queryContext);
                var unitOfWork = new EfUnitOfWork(commandContext);

                var orchestrator = new DispatchOrchestrator(
                    dateTimeProvider,
                    geoQuery,
                    Options.Create(new DispatchOptions
                    {
                        CandidateLimit = 10,
                        AwaitingAcceptTimeoutSeconds = 30,
                        AttemptTimeoutBackoffMultiplier = 1.5m,
                        WorkerBatchSize = 100,
                        MaxAttempts = 3,
                        AttemptRadiiMeters = [5000, 8000, 12000],
                        WorkerPollSeconds = 5
                    }),
                    new NoOpEventPublisher(),
                    NullLogger<DispatchOrchestrator>.Instance,
                    metrics,
                    repository,
                    unitOfWork);

                var processed = await orchestrator.ProcessTimedOutRidesAsync(CancellationToken.None);
                processed.Should().Be(1);
            }

            await using var assertionContext = new GuincheiDbContext(options);
            var persistedRide = await assertionContext.Rides.SingleAsync(entity => entity.Id == rideId);
            persistedRide.Status.Should().Be(RideStatus.Expired);
            persistedRide.ExpiredAt.Should().NotBeNull();

            var expiredHistoryCount = await assertionContext.RideStatusHistories
                .CountAsync(entity => entity.RideId == rideId && entity.Status == RideStatus.Expired);

            expiredHistoryCount.Should().Be(1);
            metrics.ExpiredCount.Should().Be(1);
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

    [Fact]
    public async Task ProcessTimedOutRidesAsync_ShouldBeIdempotent_WhenExecutedTwice()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();

            var now = DateTimeOffset.UtcNow;
            var rideId = Guid.NewGuid();
            var dispatchId = Guid.NewGuid();

            await using (var setupContext = new GuincheiDbContext(options))
            {
                await PrepareDriversAsync(setupContext, now);

                await setupContext.DriverVehicles.AddAsync(
                    new DriverVehicle(
                        Guid.NewGuid(),
                        SeedConstants.DriverTwoAccountId,
                        SeedConstants.TowServiceLeveId,
                        "IDM9P11",
                        "Veiculo Reenvio",
                        true,
                        now));

                var ride = Ride.Create(
                    rideId,
                    SeedConstants.RiderAccountId,
                    SeedConstants.TowServiceLeveId,
                    SeedConstants.DefaultRegionId,
                    new GeoPoint(-23.55052, -46.633308),
                    new GeoPoint(-23.56288, -46.65432),
                    10m,
                    20,
                    60_000,
                    1,
                    "{\"frozen\":true}",
                    now.AddMinutes(-10));

                ride.StartDispatch(now.AddMinutes(-9));
                ride.SetAwaitingDriverAccept(now.AddMinutes(-8));

                await setupContext.Rides.AddAsync(ride);
                await setupContext.RideDispatches.AddAsync(
                    new RideDispatch(dispatchId, rideId, 1, 5_000, now.AddMinutes(-3)));
                await setupContext.RideDispatchTargets.AddAsync(
                    new RideDispatchTarget(
                        Guid.NewGuid(),
                        rideId,
                        dispatchId,
                        SeedConstants.DriverOneAccountId,
                        800,
                        now.AddMinutes(-3)));

                await setupContext.SaveChangesAsync();
            }

            var dispatchOptions = Options.Create(new DispatchOptions
            {
                CandidateLimit = 10,
                AwaitingAcceptTimeoutSeconds = 30,
                MaxRideAwaitingSeconds = 1_800,
                AttemptTimeoutBackoffMultiplier = 1.5m,
                WorkerBatchSize = 100,
                MaxAttempts = 3,
                AttemptRadiiMeters = [5000, 8000, 12000],
                WorkerPollSeconds = 5
            });

            var dateTimeProvider = new FixedDateTimeProvider(now);
            var metrics = new TestRideMetrics();

            await using (var firstCommandContext = new GuincheiDbContext(options))
            await using (var firstQueryContext = new GuincheiDbContext(options))
            {
                var firstRepository = new RideRepository(firstCommandContext);
                var firstGeoQuery = new DriverGeoQuery(firstQueryContext);
                var firstUnitOfWork = new EfUnitOfWork(firstCommandContext);
                var firstOrchestrator = new DispatchOrchestrator(
                    dateTimeProvider,
                    firstGeoQuery,
                    dispatchOptions,
                    new NoOpEventPublisher(),
                    NullLogger<DispatchOrchestrator>.Instance,
                    metrics,
                    firstRepository,
                    firstUnitOfWork);

                var firstProcessed = await firstOrchestrator.ProcessTimedOutRidesAsync(CancellationToken.None);
                firstProcessed.Should().Be(1);
            }

            await using (var secondCommandContext = new GuincheiDbContext(options))
            await using (var secondQueryContext = new GuincheiDbContext(options))
            {
                var secondRepository = new RideRepository(secondCommandContext);
                var secondGeoQuery = new DriverGeoQuery(secondQueryContext);
                var secondUnitOfWork = new EfUnitOfWork(secondCommandContext);
                var secondOrchestrator = new DispatchOrchestrator(
                    dateTimeProvider,
                    secondGeoQuery,
                    dispatchOptions,
                    new NoOpEventPublisher(),
                    NullLogger<DispatchOrchestrator>.Instance,
                    metrics,
                    secondRepository,
                    secondUnitOfWork);

                var secondProcessed = await secondOrchestrator.ProcessTimedOutRidesAsync(CancellationToken.None);
                secondProcessed.Should().Be(0);
            }

            await using var assertionContext = new GuincheiDbContext(options);
            var dispatchesCount = await assertionContext.RideDispatches.CountAsync(entity => entity.RideId == rideId);
            dispatchesCount.Should().Be(2);

            var targetsCount = await assertionContext.RideDispatchTargets.CountAsync(entity => entity.RideId == rideId);
            targetsCount.Should().Be(2);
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

    [Fact]
    public async Task ProcessTimedOutRidesAsync_ShouldExpireRideByTotalTimeout()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();

            var now = DateTimeOffset.UtcNow;
            var rideId = Guid.NewGuid();
            var dispatchId = Guid.NewGuid();

            await using (var setupContext = new GuincheiDbContext(options))
            {
                await PrepareDriversAsync(setupContext, now);

                var ride = Ride.Create(
                    rideId,
                    SeedConstants.RiderAccountId,
                    SeedConstants.TowServiceLeveId,
                    SeedConstants.DefaultRegionId,
                    new GeoPoint(-23.55052, -46.633308),
                    new GeoPoint(-23.56288, -46.65432),
                    10m,
                    20,
                    60_000,
                    1,
                    "{\"frozen\":true}",
                    now.AddMinutes(-20));

                ride.StartDispatch(now.AddMinutes(-19));
                ride.SetAwaitingDriverAccept(now.AddMinutes(-18));

                await setupContext.Rides.AddAsync(ride);
                await setupContext.RideDispatches.AddAsync(
                    new RideDispatch(dispatchId, rideId, 1, 5_000, now.AddSeconds(-5)));
                await setupContext.RideDispatchTargets.AddAsync(
                    new RideDispatchTarget(
                        Guid.NewGuid(),
                        rideId,
                        dispatchId,
                        SeedConstants.DriverOneAccountId,
                        1_200,
                        now.AddSeconds(-5)));

                await setupContext.SaveChangesAsync();
            }

            await using (var commandContext = new GuincheiDbContext(options))
            await using (var queryContext = new GuincheiDbContext(options))
            {
                var repository = new RideRepository(commandContext);
                var geoQuery = new DriverGeoQuery(queryContext);
                var unitOfWork = new EfUnitOfWork(commandContext);
                var orchestrator = new DispatchOrchestrator(
                    new FixedDateTimeProvider(now),
                    geoQuery,
                    Options.Create(new DispatchOptions
                    {
                        CandidateLimit = 10,
                        AwaitingAcceptTimeoutSeconds = 30,
                        MaxRideAwaitingSeconds = 120,
                        AttemptTimeoutBackoffMultiplier = 1.4m,
                        WorkerBatchSize = 100,
                        MaxAttempts = 3,
                        AttemptRadiiMeters = [5000, 8000, 12000],
                        WorkerPollSeconds = 5
                    }),
                    new NoOpEventPublisher(),
                    NullLogger<DispatchOrchestrator>.Instance,
                    new TestRideMetrics(),
                    repository,
                    unitOfWork);

                var processed = await orchestrator.ProcessTimedOutRidesAsync(CancellationToken.None);
                processed.Should().Be(1);
            }

            await using var assertionContext = new GuincheiDbContext(options);
            var rideAfterProcessing = await assertionContext.Rides.SingleAsync(entity => entity.Id == rideId);
            rideAfterProcessing.Status.Should().Be(RideStatus.Expired);

            var latestDispatch = await assertionContext.RideDispatches
                .Where(entity => entity.RideId == rideId)
                .OrderByDescending(entity => entity.AttemptNumber)
                .FirstAsync();
            latestDispatch.IsCompleted.Should().BeTrue();

            var target = await assertionContext.RideDispatchTargets.SingleAsync(entity => entity.RideId == rideId);
            target.Status.Should().Be(RideDispatchTargetStatus.Timeout);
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

    private static async Task PrepareDriversAsync(GuincheiDbContext context, DateTimeOffset now)
    {
        var driverOne = await context.Drivers.SingleAsync(entity => entity.AccountId == SeedConstants.DriverOneAccountId);
        var driverTwo = await context.Drivers.SingleAsync(entity => entity.AccountId == SeedConstants.DriverTwoAccountId);

        driverOne.SetOnline(true, now);
        driverTwo.SetOnline(true, now);

        var locationOne = await context.DriverLocations.SingleAsync(entity => entity.DriverAccountId == SeedConstants.DriverOneAccountId);
        var locationTwo = await context.DriverLocations.SingleAsync(entity => entity.DriverAccountId == SeedConstants.DriverTwoAccountId);

        locationOne.UpdatePoint(new GeoPoint(-23.55052, -46.633308), now);
        locationTwo.UpdatePoint(new GeoPoint(-23.554500, -46.640000), now);
    }

    private sealed class FixedDateTimeProvider : IDateTimeProvider
    {
        public FixedDateTimeProvider(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class TestRideMetrics : IRideMetrics
    {
        public int ExpiredCount { get; private set; }

        public void IncrementRideCreated(Guid rideId, Guid riderAccountId)
        {
        }

        public void IncrementRideAccepted(Guid rideId, Guid driverAccountId)
        {
        }

        public void IncrementRideExpired(Guid rideId)
        {
            ExpiredCount += 1;
        }
    }

    private sealed class NoOpEventPublisher : IEventPublisher
    {
        public Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
