using FluentAssertions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Payments.Commands.ConfirmRidePayment;
using Guinchei.Application.Payments.Commands.RegisterRidePayment;
using Guinchei.Application.Payments.Queries.GetRidePayment;
using Guinchei.Domain.Common;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Tests;

public sealed class RidePaymentHandlersTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid TowServiceTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RegionId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task RegisterPayment_ShouldFail_WhenRideIsNotFinished()
    {
        var ride = CreateAwaitingRide();
        var repository = new InMemoryRideRepository(ride);
        var unitOfWork = new RecordingUnitOfWork();
        var handler = new RegisterRidePaymentHandler(
            new FixedDateTimeProvider(Now.AddMinutes(10)),
            repository,
            unitOfWork,
            new RegisterRidePaymentCommandValidator());

        var action = () => handler.ExecuteAsync(
            new RegisterRidePaymentCommand(
                ride.Id,
                PaymentMethod.Pix,
                65_000,
                "Pagamento combinado",
                null,
                ride.RiderAccountId),
            CancellationToken.None);

        await action.Should().ThrowAsync<DomainException>();
        unitOfWork.SaveChangesCalls.Should().Be(0);
    }

    [Fact]
    public async Task RegisterPayment_ShouldFail_WhenActorIsNotParticipant()
    {
        var ride = CreateFinishedRide();
        var repository = new InMemoryRideRepository(ride);
        var unitOfWork = new RecordingUnitOfWork();
        var handler = new RegisterRidePaymentHandler(
            new FixedDateTimeProvider(Now.AddMinutes(10)),
            repository,
            unitOfWork,
            new RegisterRidePaymentCommandValidator());

        var action = () => handler.ExecuteAsync(
            new RegisterRidePaymentCommand(
                ride.Id,
                PaymentMethod.Cash,
                65_000,
                "Pagamento offline",
                null,
                Guid.NewGuid()),
            CancellationToken.None);

        await action.Should().ThrowAsync<Guinchei.Application.Common.Exceptions.ForbiddenException>();
        unitOfWork.SaveChangesCalls.Should().Be(0);
    }

    [Fact]
    public async Task RegisterPayment_ShouldPersistDeclaredPayment_WhenRideIsFinished()
    {
        var ride = CreateFinishedRide();
        var repository = new InMemoryRideRepository(ride);
        var unitOfWork = new RecordingUnitOfWork();
        var handler = new RegisterRidePaymentHandler(
            new FixedDateTimeProvider(Now.AddMinutes(10)),
            repository,
            unitOfWork,
            new RegisterRidePaymentCommandValidator());

        var result = await handler.ExecuteAsync(
            new RegisterRidePaymentCommand(
                ride.Id,
                PaymentMethod.CardExternal,
                67_500,
                "Cartao na maquininha",
                ["https://cdn.guinchei.local/evidencias/recibo.png"],
                ride.DriverAccountId!.Value),
            CancellationToken.None);

        result.RideId.Should().Be(ride.Id);
        result.Payment.Status.Should().Be(PaymentStatus.Declared);
        result.Payment.Method.Should().Be(PaymentMethod.CardExternal);
        result.Payment.AmountCents.Should().Be(67_500);
        result.Payment.RegisteredByAccountId.Should().Be(ride.DriverAccountId);
        result.Payment.EvidenceJson.Should().Contain("recibo.png");
        unitOfWork.SaveChangesCalls.Should().Be(1);
    }

    [Fact]
    public async Task ConfirmPayment_ShouldRequireRider()
    {
        var ride = CreateFinishedRide();
        var payment = RidePayment.Declare(
            Guid.NewGuid(),
            ride.Id,
            PaymentMethod.Pix,
            65_000,
            ride.DriverAccountId,
            null,
            null,
            Now.AddMinutes(8));
        var repository = new InMemoryRideRepository(ride, payment);
        var unitOfWork = new RecordingUnitOfWork();
        var handler = new ConfirmRidePaymentHandler(
            new FixedDateTimeProvider(Now.AddMinutes(10)),
            repository,
            unitOfWork,
            new ConfirmRidePaymentCommandValidator());

        var action = () => handler.ExecuteAsync(
            new ConfirmRidePaymentCommand(ride.Id, ride.DriverAccountId!.Value),
            CancellationToken.None);

        await action.Should().ThrowAsync<Guinchei.Application.Common.Exceptions.ForbiddenException>();
        unitOfWork.SaveChangesCalls.Should().Be(0);
    }

    [Fact]
    public async Task ConfirmPayment_ShouldMarkPaymentAsConfirmed()
    {
        var ride = CreateFinishedRide();
        var payment = RidePayment.Declare(
            Guid.NewGuid(),
            ride.Id,
            PaymentMethod.Pix,
            65_000,
            ride.DriverAccountId,
            null,
            null,
            Now.AddMinutes(8));
        var repository = new InMemoryRideRepository(ride, payment);
        var unitOfWork = new RecordingUnitOfWork();
        var handler = new ConfirmRidePaymentHandler(
            new FixedDateTimeProvider(Now.AddMinutes(10)),
            repository,
            unitOfWork,
            new ConfirmRidePaymentCommandValidator());

        var result = await handler.ExecuteAsync(
            new ConfirmRidePaymentCommand(ride.Id, ride.RiderAccountId),
            CancellationToken.None);

        result.Payment.Status.Should().Be(PaymentStatus.Confirmed);
        result.Payment.ConfirmedByAccountId.Should().Be(ride.RiderAccountId);
        result.Payment.ConfirmedAt.Should().Be(Now.AddMinutes(10));
        unitOfWork.SaveChangesCalls.Should().Be(1);
    }

    [Fact]
    public async Task GetPayment_ShouldReturnDetails_ForRideParticipant()
    {
        var ride = CreateFinishedRide();
        var payment = RidePayment.Declare(
            Guid.NewGuid(),
            ride.Id,
            PaymentMethod.Other,
            62_000,
            ride.RiderAccountId,
            "Pagamento em aberto para conferencia",
            null,
            Now.AddMinutes(8));
        var repository = new InMemoryRideRepository(ride, payment);
        var handler = new GetRidePaymentHandler(repository, new GetRidePaymentQueryValidator());

        var result = await handler.ExecuteAsync(
            new GetRidePaymentQuery(ride.Id, ride.DriverAccountId!.Value),
            CancellationToken.None);

        result.RideId.Should().Be(ride.Id);
        result.Payment.AmountCents.Should().Be(62_000);
        result.Payment.Method.Should().Be(PaymentMethod.Other);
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

    private static Ride CreateFinishedRide()
    {
        var ride = CreateAwaitingRide();
        ride.Accept(Guid.NewGuid(), Now.AddMinutes(3));
        ride.SetOnTheWay(Now.AddMinutes(4));
        ride.SetArrived(Now.AddMinutes(5));
        ride.StartService(Now.AddMinutes(6));
        ride.Finish(65_000, Now.AddMinutes(7));
        return ride;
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

    private sealed class InMemoryRideRepository : IRideRepository
    {
        private readonly Dictionary<Guid, Ride> _rides = [];
        private readonly Dictionary<Guid, RidePayment> _paymentsByRideId = [];

        public InMemoryRideRepository(Ride ride, RidePayment? payment = null)
        {
            _rides[ride.Id] = ride;

            if (payment is not null)
            {
                _paymentsByRideId[payment.RideId] = payment;
            }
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
            throw new NotSupportedException();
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
            throw new NotSupportedException();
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
            _paymentsByRideId.TryGetValue(rideId, out var payment);
            return Task.FromResult(payment);
        }

        public Task AddPaymentAsync(RidePayment payment, CancellationToken cancellationToken)
        {
            _paymentsByRideId[payment.RideId] = payment;
            return Task.CompletedTask;
        }

        public Task UpdatePaymentAsync(RidePayment payment, CancellationToken cancellationToken)
        {
            _paymentsByRideId[payment.RideId] = payment;
            return Task.CompletedTask;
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
