using FluentAssertions;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Rides.Commands.AcceptRide;
using Guinchei.Application.Rides.Commands.UpdateRideStatus;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Rides;
using Microsoft.Extensions.Logging.Abstractions;

namespace Guinchei.Application.Tests;

public sealed class RideOperationalSecurityTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid TowServiceTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RegionId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task AcceptRide_ShouldFail_WhenDriverIsOffline()
    {
        var ride = CreateAwaitingRide();
        var driver = BuildDriver(Guid.NewGuid(), DriverApprovalStatus.Approved, isOnline: false);
        var rideRepository = new InMemoryRideRepository(ride, Now);
        var driverRepository = new InMemoryDriverRepository(driver);

        var handler = new AcceptRideHandler(
            new NoOpEventPublisher(),
            driverRepository,
            NullLogger<AcceptRideHandler>.Instance,
            new NoOpRideMetrics(),
            rideRepository,
            new AcceptRideCommandValidator());

        var action = () => handler.ExecuteAsync(new AcceptRideCommand(ride.Id, driver.AccountId), CancellationToken.None);

        await action.Should().ThrowAsync<ConflictException>()
            .WithMessage("Driver must be online to accept rides.");
    }

    [Fact]
    public async Task AcceptRide_ShouldFail_WhenDriverIsNotApproved()
    {
        var ride = CreateAwaitingRide();
        var driver = BuildDriver(Guid.NewGuid(), DriverApprovalStatus.Pending, isOnline: false);
        var rideRepository = new InMemoryRideRepository(ride, Now);
        var driverRepository = new InMemoryDriverRepository(driver);

        var handler = new AcceptRideHandler(
            new NoOpEventPublisher(),
            driverRepository,
            NullLogger<AcceptRideHandler>.Instance,
            new NoOpRideMetrics(),
            rideRepository,
            new AcceptRideCommandValidator());

        var action = () => handler.ExecuteAsync(new AcceptRideCommand(ride.Id, driver.AccountId), CancellationToken.None);

        await action.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("Only approved drivers can accept rides.");
    }

    [Fact]
    public async Task UpdateRideStatus_ShouldFail_WhenActorIsNotAssignedDriver()
    {
        var assignedDriverId = Guid.NewGuid();
        var anotherDriverId = Guid.NewGuid();
        var ride = CreateAwaitingRide();
        ride.Accept(assignedDriverId, Now.AddMinutes(3));

        var handler = new UpdateRideStatusHandler(
            new FixedDateTimeProvider(Now.AddMinutes(4)),
            new NoOpEventPublisher(),
            new InMemoryRideRepository(ride, Now),
            new RecordingUnitOfWork(),
            new UpdateRideStatusCommandValidator());

        var action = () => handler.ExecuteAsync(
            new UpdateRideStatusCommand(ride.Id, RideStatus.OnTheWay, anotherDriverId, "A caminho", null),
            CancellationToken.None);

        await action.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("Only the assigned driver can update ride status.");
    }

    private static Ride CreateAwaitingRide()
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

        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));
        return ride;
    }

    private static Driver BuildDriver(Guid accountId, DriverApprovalStatus status, bool isOnline)
    {
        var driver = new Driver(accountId, 12, Now);
        driver.SetApprovalStatus(status, Now.AddMinutes(1));

        if (isOnline)
        {
            driver.SetOnline(true, Now.AddMinutes(2));
        }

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
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(1);
        }
    }

    private sealed class NoOpEventPublisher : IEventPublisher
    {
        public Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class NoOpRideMetrics : IRideMetrics
    {
        public void IncrementRideAccepted(Guid rideId, Guid driverAccountId)
        {
        }

        public void IncrementRideCreated(Guid rideId, Guid riderAccountId)
        {
        }

        public void IncrementRideExpired(Guid rideId)
        {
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

        public Task UpsertLocationAsync(Guid accountId, NetTopologySuite.Geometries.Point location, DateTimeOffset seenAt, CancellationToken cancellationToken)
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

    private sealed class InMemoryRideRepository : IRideRepository
    {
        private readonly DateTimeOffset _now;
        private readonly Dictionary<Guid, Ride> _rides = [];

        public InMemoryRideRepository(Ride ride, DateTimeOffset now)
        {
            _now = now;
            _rides[ride.Id] = ride;
        }

        public Task<Ride?> GetByIdAsync(Guid rideId, CancellationToken cancellationToken)
        {
            _rides.TryGetValue(rideId, out var ride);
            return Task.FromResult(ride);
        }

        public Task<IReadOnlyCollection<Ride>> ListActiveRidesAsync(int limit, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task AddAsync(Ride ride, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task UpdateAsync(Ride ride, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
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
            return Task.CompletedTask;
        }

        public Task AddDispatchAsync(RideDispatch dispatch, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<RideDispatchTarget>> AddDispatchTargetsAsync(
            IEnumerable<RideDispatchTarget> targets,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<RideDispatch?> GetLatestDispatchAsync(Guid rideId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<RideDispatch?> GetDispatchByAttemptAsync(Guid rideId, int attemptNumber, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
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
