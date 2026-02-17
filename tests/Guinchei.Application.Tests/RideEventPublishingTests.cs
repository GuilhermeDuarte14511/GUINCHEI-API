using FluentAssertions;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Application.Dispatch;
using Guinchei.Application.Pricing.Services;
using Guinchei.Application.Rides.Commands.AcceptRide;
using Guinchei.Application.Rides.Commands.CancelRide;
using Guinchei.Application.Rides.Commands.CreateRide;
using Guinchei.Application.Rides.Commands.EstimateRide;
using Guinchei.Application.Rides.Commands.UpdateRideStatus;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Pricing;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Riders;
using Guinchei.Domain.Rides;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;

namespace Guinchei.Application.Tests;

public sealed class RideEventPublishingTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid TowServiceTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RegionId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task CreateRide_ShouldPublishRideCreatedAndRideOfferedEvents()
    {
        var riderAccountId = Guid.NewGuid();
        var driverOneId = Guid.NewGuid();
        var driverTwoId = Guid.NewGuid();

        var dateTimeProvider = new FixedDateTimeProvider(Now);
        var rideRepository = new InMemoryRideRepository(Now);
        var riderRepository = new InMemoryRiderRepository(Now);
        var unitOfWork = new RecordingUnitOfWork();
        var eventPublisher = new RecordingEventPublisher();
        var metrics = new RecordingRideMetrics();
        var geoQuery = new StaticDriverGeoQuery(
            [
                new NearbyDriverCandidate(driverOneId, 750),
                new NearbyDriverCandidate(driverTwoId, 1450)
            ]);
        var estimateHandler = new EstimateRideHandler(
            dateTimeProvider,
            new StaticPricingRuleRepository(Now),
            new StaticRouteService(new RouteEstimate(12.6m, 25)),
            new PricingCalculator(),
            new EstimateRideCommandValidator());

        var handler = new CreateRideHandler(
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
            eventPublisher,
            estimateHandler,
            NullLogger<CreateRideHandler>.Instance,
            metrics,
            rideRepository,
            riderRepository,
            unitOfWork,
            new CreateRideCommandValidator());

        var result = await handler.ExecuteAsync(
            new CreateRideCommand(
                riderAccountId,
                -23.55052,
                -46.633308,
                -23.56288,
                -46.65432,
                "LEVE",
                "SP_CAPITAL",
                1.0m,
                ["NIGHT"]),
            CancellationToken.None);

        result.Status.Should().Be(RideStatus.AwaitingDriverAccept);
        riderRepository.EnsureCreatedCalls.Should().Be(1);
        unitOfWork.SaveChangesCalls.Should().Be(1);
        metrics.Created.Count.Should().Be(1);

        var createdEvent = eventPublisher.Events.OfType<RideCreatedIntegrationEvent>().Single();
        createdEvent.RideId.Should().Be(result.RideId);
        createdEvent.RiderAccountId.Should().Be(riderAccountId);
        createdEvent.Status.Should().Be(RideStatus.AwaitingDriverAccept);
        createdEvent.PricingVersion.Should().Be(1);

        var offeredEvents = eventPublisher.Events.OfType<RideOfferedIntegrationEvent>().ToArray();
        offeredEvents.Should().HaveCount(2);
        offeredEvents.Select(eventItem => eventItem.DriverAccountId)
            .Should()
            .BeEquivalentTo([driverOneId, driverTwoId]);
    }

    [Fact]
    public async Task AcceptRide_ShouldPublishRideAcceptedEvent()
    {
        var ride = CreateAwaitingRide(Now);
        var driverAccountId = Guid.NewGuid();
        var driver = BuildApprovedOnlineDriver(driverAccountId);
        var repository = new InMemoryRideRepository(Now, ride);
        var driverRepository = new InMemoryDriverRepository(driver);
        var publisher = new RecordingEventPublisher();
        var metrics = new RecordingRideMetrics();

        var handler = new AcceptRideHandler(
            publisher,
            driverRepository,
            NullLogger<AcceptRideHandler>.Instance,
            metrics,
            repository,
            new AcceptRideCommandValidator());

        var result = await handler.ExecuteAsync(new AcceptRideCommand(ride.Id, driverAccountId), CancellationToken.None);

        result.Accepted.Should().BeTrue();
        metrics.Accepted.Count.Should().Be(1);

        var acceptedEvent = publisher.Events.OfType<RideAcceptedIntegrationEvent>().Single();
        acceptedEvent.RideId.Should().Be(ride.Id);
        acceptedEvent.RiderAccountId.Should().Be(ride.RiderAccountId);
        acceptedEvent.DriverAccountId.Should().Be(driverAccountId);
        acceptedEvent.Status.Should().Be(RideStatus.Accepted);
    }

    [Fact]
    public async Task UpdateRideStatus_ShouldPublishRideStatusChangedEvent()
    {
        var ride = CreateAwaitingRide(Now);
        var driverAccountId = Guid.NewGuid();
        ride.Accept(driverAccountId, Now.AddMinutes(3));

        var dateTimeProvider = new FixedDateTimeProvider(Now.AddMinutes(4));
        var repository = new InMemoryRideRepository(Now, ride);
        var unitOfWork = new RecordingUnitOfWork();
        var publisher = new RecordingEventPublisher();

        var handler = new UpdateRideStatusHandler(
            dateTimeProvider,
            publisher,
            repository,
            unitOfWork,
            new UpdateRideStatusCommandValidator());

        var result = await handler.ExecuteAsync(
            new UpdateRideStatusCommand(
                ride.Id,
                RideStatus.OnTheWay,
                driverAccountId,
                "A caminho do cliente",
                null),
            CancellationToken.None);

        result.Status.Should().Be(RideStatus.OnTheWay);
        unitOfWork.SaveChangesCalls.Should().Be(1);

        var statusChangedEvent = publisher.Events.OfType<RideStatusChangedIntegrationEvent>().Single();
        statusChangedEvent.RideId.Should().Be(ride.Id);
        statusChangedEvent.RiderAccountId.Should().Be(ride.RiderAccountId);
        statusChangedEvent.DriverAccountId.Should().Be(driverAccountId);
        statusChangedEvent.Status.Should().Be(RideStatus.OnTheWay);
        statusChangedEvent.Reason.Should().Be("A caminho do cliente");
    }

    [Fact]
    public async Task CancelRide_ShouldPublishRideCanceledEvent()
    {
        var ride = Ride.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            TowServiceTypeId,
            RegionId,
            new GeoPoint(-23.55052, -46.633308),
            new GeoPoint(-23.56288, -46.65432),
            10m,
            20,
            60_000,
            1,
            "{}",
            Now);
        var canceledByAccountId = ride.RiderAccountId;

        var dateTimeProvider = new FixedDateTimeProvider(Now.AddMinutes(2));
        var repository = new InMemoryRideRepository(Now, ride);
        var unitOfWork = new RecordingUnitOfWork();
        var publisher = new RecordingEventPublisher();

        var handler = new CancelRideHandler(
            dateTimeProvider,
            publisher,
            NullLogger<CancelRideHandler>.Instance,
            repository,
            unitOfWork,
            new CancelRideCommandValidator());

        var result = await handler.ExecuteAsync(
            new CancelRideCommand(ride.Id, "Cliente desistiu", canceledByAccountId),
            CancellationToken.None);

        result.Status.Should().Be(RideStatus.Canceled);
        unitOfWork.SaveChangesCalls.Should().Be(1);

        var canceledEvent = publisher.Events.OfType<RideCanceledIntegrationEvent>().Single();
        canceledEvent.RideId.Should().Be(ride.Id);
        canceledEvent.RiderAccountId.Should().Be(ride.RiderAccountId);
        canceledEvent.CanceledByAccountId.Should().Be(canceledByAccountId);
        canceledEvent.Status.Should().Be(RideStatus.Canceled);
        canceledEvent.Reason.Should().Be("Cliente desistiu");
    }

    private static Ride CreateAwaitingRide(DateTimeOffset now)
    {
        var ride = Ride.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            TowServiceTypeId,
            RegionId,
            new GeoPoint(-23.55052, -46.633308),
            new GeoPoint(-23.56288, -46.65432),
            10m,
            20,
            60_000,
            1,
            "{}",
            now);

        ride.StartDispatch(now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(now.AddMinutes(2));
        return ride;
    }

    private static Driver BuildApprovedOnlineDriver(Guid accountId)
    {
        var driver = new Driver(accountId, 12, Now);
        driver.SetApprovalStatus(DriverApprovalStatus.Approved, Now.AddMinutes(1));
        driver.SetOnline(true, Now.AddMinutes(2));
        return driver;
    }

    private sealed class FixedDateTimeProvider : IDateTimeProvider
    {
        public FixedDateTimeProvider(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class RecordingUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalls += 1;
            return Task.FromResult(1);
        }
    }

    private sealed class RecordingEventPublisher : IEventPublisher
    {
        public List<IIntegrationEvent> Events { get; } = [];

        public Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
        {
            Events.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingRideMetrics : IRideMetrics
    {
        public List<(Guid RideId, Guid RiderAccountId)> Created { get; } = [];
        public List<(Guid RideId, Guid DriverAccountId)> Accepted { get; } = [];
        public List<Guid> Expired { get; } = [];

        public void IncrementRideCreated(Guid rideId, Guid riderAccountId)
        {
            Created.Add((rideId, riderAccountId));
        }

        public void IncrementRideAccepted(Guid rideId, Guid driverAccountId)
        {
            Accepted.Add((rideId, driverAccountId));
        }

        public void IncrementRideExpired(Guid rideId)
        {
            Expired.Add(rideId);
        }
    }

    private sealed class InMemoryRiderRepository : IRiderRepository
    {
        private readonly DateTimeOffset _now;
        private readonly Dictionary<Guid, Rider> _riders = [];

        public InMemoryRiderRepository(DateTimeOffset now)
        {
            _now = now;
        }

        public int EnsureCreatedCalls { get; private set; }

        public Task<Rider?> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken)
        {
            _riders.TryGetValue(accountId, out var rider);
            return Task.FromResult(rider);
        }

        public Task<Rider> EnsureCreatedAsync(Guid accountId, CancellationToken cancellationToken)
        {
            EnsureCreatedCalls += 1;

            if (_riders.TryGetValue(accountId, out var existing))
            {
                return Task.FromResult(existing);
            }

            var created = new Rider(accountId, null, _now);
            _riders[accountId] = created;
            return Task.FromResult(created);
        }

        public Task UpdateAsync(Rider rider, CancellationToken cancellationToken)
        {
            _riders[rider.AccountId] = rider;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryDriverRepository : IDriverRepository
    {
        private readonly Dictionary<Guid, Driver> _drivers = [];

        public InMemoryDriverRepository(params Driver[] drivers)
        {
            foreach (var driver in drivers)
            {
                _drivers[driver.AccountId] = driver;
            }
        }

        public Task<Driver?> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken)
        {
            _drivers.TryGetValue(accountId, out var driver);
            return Task.FromResult(driver);
        }

        public Task<Driver> EnsureCreatedAsync(Guid accountId, double serviceRadiusKm, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task SetOnlineAsync(Guid accountId, bool isOnline, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpdateApprovalStatusAsync(Guid accountId, DriverApprovalStatus status, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpsertLocationAsync(Guid accountId, Point location, DateTimeOffset seenAt, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddVehicleAsync(DriverVehicle vehicle, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<DriverVehicle>> ListVehiclesAsync(Guid accountId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task RegisterRatingAsync(Guid accountId, int score, DateTimeOffset now, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class StaticDriverGeoQuery : IDriverGeoQuery
    {
        private readonly IReadOnlyCollection<NearbyDriverCandidate> _candidates;

        public StaticDriverGeoQuery(IReadOnlyCollection<NearbyDriverCandidate> candidates)
        {
            _candidates = candidates;
        }

        public Task<IReadOnlyCollection<NearbyDriverCandidate>> FindNearestDriversAsync(
            Point originPoint,
            double radiusMeters,
            int limit,
            Guid? towServiceTypeId,
            IReadOnlyCollection<Guid>? excludedDriverAccountIds,
            CancellationToken cancellationToken)
        {
            var excluded = excludedDriverAccountIds ?? [];

            var drivers = _candidates
                .Where(candidate => !excluded.Contains(candidate.DriverAccountId))
                .Take(limit)
                .ToArray();

            return Task.FromResult<IReadOnlyCollection<NearbyDriverCandidate>>(drivers);
        }
    }

    private sealed class StaticRouteService : IRouteService
    {
        private readonly RouteEstimate _routeEstimate;

        public StaticRouteService(RouteEstimate routeEstimate)
        {
            _routeEstimate = routeEstimate;
        }

        public Task<RouteEstimate> EstimateRouteAsync(GeoPoint origin, GeoPoint destination, CancellationToken cancellationToken)
        {
            return Task.FromResult(_routeEstimate);
        }
    }

    private sealed class StaticPricingRuleRepository : IPricingRuleRepository
    {
        private readonly FuelPrice _fuelPrice;
        private readonly List<PricingModifier> _modifiers;
        private readonly Region _region;
        private readonly PricingRule _rule;
        private readonly TowServiceType _towServiceType;

        public StaticPricingRuleRepository(DateTimeOffset now)
        {
            _region = new Region(RegionId, "SP_CAPITAL", "Sao Paulo", true, now);
            _towServiceType = new TowServiceType(TowServiceTypeId, "LEVE", "Leve", 5m, now);
            _rule = new PricingRule(
                Guid.NewGuid(),
                _region.Id,
                _towServiceType.Id,
                PricingStrategyType.FuelBased,
                10_000,
                5m,
                5m,
                2m,
                null,
                null,
                null,
                1m,
                2m,
                1,
                now);
            _fuelPrice = new FuelPrice(Guid.NewGuid(), _region.Id, FuelType.DieselS10, 620, 1, now);
            _modifiers =
            [
                new PricingModifier(Guid.NewGuid(), _region.Id, "NIGHT", ModifierType.Percent, null, 15m, 10, now)
            ];
        }

        public Task<PricingRule?> GetActiveRuleAsync(
            Guid regionId,
            Guid towServiceTypeId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<PricingRule?>(_rule);
        }

        public Task<PricingRule?> GetRuleByIdAsync(Guid pricingRuleId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<PricingRule>> ListRulesAsync(
            Guid? regionId,
            Guid? towServiceTypeId,
            bool includeInactive,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<int> GetLatestRuleVersionAsync(Guid regionId, Guid towServiceTypeId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddRuleAsync(PricingRule rule, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpdateRuleAsync(PricingRule rule, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<FuelPrice?> GetActiveFuelPriceAsync(
            Guid regionId,
            FuelType fuelType,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<FuelPrice?>(_fuelPrice);
        }

        public Task<IReadOnlyCollection<FuelPrice>> ListFuelPricesAsync(
            Guid? regionId,
            FuelType? fuelType,
            bool includeInactive,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<int> GetLatestFuelPriceVersionAsync(Guid regionId, FuelType fuelType, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddFuelPriceAsync(FuelPrice fuelPrice, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpdateFuelPriceAsync(FuelPrice fuelPrice, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<PricingModifier>> ListActiveModifiersAsync(
            Guid regionId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<PricingModifier>>(_modifiers);
        }

        public Task<PricingModifier?> GetModifierByIdAsync(Guid modifierId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<PricingModifier>> ListModifiersAsync(
            Guid regionId,
            bool includeInactive,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddModifierAsync(PricingModifier modifier, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpdateModifierAsync(PricingModifier modifier, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<Region?> GetRegionByCodeAsync(string regionCode, CancellationToken cancellationToken)
        {
            return Task.FromResult<Region?>(_region);
        }

        public Task<Region?> GetRegionByIdAsync(Guid regionId, CancellationToken cancellationToken)
        {
            return Task.FromResult<Region?>(_region);
        }

        public Task<Region?> GetDefaultRegionAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<Region?>(_region);
        }

        public Task<TowServiceType?> GetTowServiceTypeByCodeAsync(string serviceTypeCode, CancellationToken cancellationToken)
        {
            return Task.FromResult<TowServiceType?>(_towServiceType);
        }

        public Task<TowServiceType?> GetTowServiceTypeByIdAsync(Guid towServiceTypeId, CancellationToken cancellationToken)
        {
            return Task.FromResult<TowServiceType?>(_towServiceType);
        }
    }

    private sealed class InMemoryRideRepository : IRideRepository
    {
        private readonly Dictionary<Guid, Ride> _rides = [];
        private readonly DateTimeOffset _now;

        public InMemoryRideRepository(DateTimeOffset now, params Ride[] rides)
        {
            _now = now;

            foreach (var ride in rides)
            {
                _rides[ride.Id] = ride;
            }
        }

        public List<RideStatusHistory> StatusHistory { get; } = [];
        public List<RideDispatch> Dispatches { get; } = [];
        public List<RideDispatchTarget> DispatchTargets { get; } = [];

        public Task<Ride?> GetByIdAsync(Guid rideId, CancellationToken cancellationToken)
        {
            _rides.TryGetValue(rideId, out var ride);
            return Task.FromResult(ride);
        }

        public Task<IReadOnlyCollection<Ride>> ListActiveRidesAsync(int limit, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<Ride>>(_rides.Values.Take(limit).ToArray());
        }

        public Task AddAsync(Ride ride, CancellationToken cancellationToken)
        {
            _rides[ride.Id] = ride;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Ride ride, CancellationToken cancellationToken)
        {
            _rides[ride.Id] = ride;
            return Task.CompletedTask;
        }

        public Task<bool> TryAcceptRideAsync(Guid rideId, Guid driverAccountId, CancellationToken cancellationToken)
        {
            if (!_rides.TryGetValue(rideId, out var ride))
            {
                return Task.FromResult(false);
            }

            try
            {
                ride.Accept(driverAccountId, _now.AddMinutes(5));
                return Task.FromResult(true);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        public Task<bool> TryDeclineRideAsync(Guid rideId, Guid driverAccountId, string reason, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<bool> TryExpireRideAsync(Guid rideId, string reason, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddStatusHistoryAsync(RideStatusHistory history, CancellationToken cancellationToken)
        {
            StatusHistory.Add(history);
            return Task.CompletedTask;
        }

        public Task AddDispatchAsync(RideDispatch dispatch, CancellationToken cancellationToken)
        {
            if (Dispatches.All(entity => entity.RideId != dispatch.RideId || entity.AttemptNumber != dispatch.AttemptNumber))
            {
                Dispatches.Add(dispatch);
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<RideDispatchTarget>> AddDispatchTargetsAsync(
            IEnumerable<RideDispatchTarget> targets,
            CancellationToken cancellationToken)
        {
            var createdTargets = targets
                .Where(target => DispatchTargets.All(
                    existing => existing.RideId != target.RideId || existing.DriverAccountId != target.DriverAccountId))
                .ToArray();

            DispatchTargets.AddRange(createdTargets);
            return Task.FromResult<IReadOnlyCollection<RideDispatchTarget>>(createdTargets);
        }

        public Task<RideDispatch?> GetLatestDispatchAsync(Guid rideId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<RideDispatch?> GetDispatchByAttemptAsync(Guid rideId, int attemptNumber, CancellationToken cancellationToken)
        {
            var dispatch = Dispatches.SingleOrDefault(
                entity => entity.RideId == rideId && entity.AttemptNumber == attemptNumber);

            return Task.FromResult(dispatch);
        }

        public Task MarkDispatchTargetsTimeoutAsync(Guid rideDispatchId, DateTimeOffset now, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<Ride>> GetAwaitingAcceptRidesAsync(int limit, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<Guid>> ListNotifiedDriverIdsAsync(Guid rideId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<RidePayment?> GetPaymentByRideIdAsync(Guid rideId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddPaymentAsync(RidePayment payment, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpdatePaymentAsync(RidePayment payment, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddRatingAsync(Rating rating, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<bool> HasRatingFromAccountAsync(Guid rideId, Guid fromAccountId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
