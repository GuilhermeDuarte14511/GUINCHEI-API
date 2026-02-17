using FluentAssertions;
using Guinchei.Domain.Common;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Rides;

namespace Guinchei.Domain.Tests;

public sealed class RideTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ShouldInitializeRideWithCreatedStatus()
    {
        var ride = CreateRide();

        ride.Status.Should().Be(RideStatus.Created);
        ride.DriverAccountId.Should().BeNull();
        ride.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public void Accept_ShouldSetDriverWhenRideIsAwaitingAccept()
    {
        var ride = CreateRide();
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));

        var driverId = Guid.NewGuid();
        ride.Accept(driverId, Now.AddMinutes(3));

        ride.Status.Should().Be(RideStatus.Accepted);
        ride.DriverAccountId.Should().Be(driverId);
        ride.AcceptedAt.Should().Be(Now.AddMinutes(3));
    }

    [Fact]
    public void TransitionTo_Finished_ShouldUseEstimatedPrice_WhenFinalPriceIsNotProvided()
    {
        const string pricingBreakdown = "{\"base\":10000,\"modifiers\":[\"NIGHT\"]}";

        var ride = CreateRide(pricingBreakdown: pricingBreakdown, estimatedPriceCents: 65_000);
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));
        ride.Accept(Guid.NewGuid(), Now.AddMinutes(3));
        ride.SetOnTheWay(Now.AddMinutes(4));
        ride.SetArrived(Now.AddMinutes(5));
        ride.StartService(Now.AddMinutes(6));

        ride.TransitionTo(RideStatus.Finished, Now.AddMinutes(7));

        ride.FinalPriceCents.Should().Be(ride.EstimatedPriceCents);
        ride.PricingBreakdownJson.Should().Be(pricingBreakdown);
        ride.PricingVersion.Should().Be(1);
    }

    [Theory]
    [InlineData(RideStatus.Arrived)]
    [InlineData(RideStatus.InService)]
    [InlineData(RideStatus.Finished)]
    [InlineData(RideStatus.Expired)]
    public void TransitionTo_ShouldThrow_WhenTransitionIsInvalidFromCreated(RideStatus targetStatus)
    {
        var ride = CreateRide();

        var action = () => ride.TransitionTo(targetStatus, Now.AddMinutes(1));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void SetArrived_ShouldThrow_WhenRideIsNotOnTheWay()
    {
        var ride = CreateRide();
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));
        ride.Accept(Guid.NewGuid(), Now.AddMinutes(3));

        var action = () => ride.SetArrived(Now.AddMinutes(4));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void Finish_ShouldSucceed_WhenLifecycleIsValid()
    {
        var ride = CreateRide();
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));
        ride.Accept(Guid.NewGuid(), Now.AddMinutes(3));
        ride.SetOnTheWay(Now.AddMinutes(4));
        ride.SetArrived(Now.AddMinutes(5));
        ride.StartService(Now.AddMinutes(6));

        ride.Finish(123_456, Now.AddMinutes(7));

        ride.Status.Should().Be(RideStatus.Finished);
        ride.FinalPriceCents.Should().Be(123_456);
        ride.FinishedAt.Should().Be(Now.AddMinutes(7));
    }

    [Fact]
    public void Cancel_ShouldThrow_WhenRideIsAlreadyFinished()
    {
        var ride = CreateRide();
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));
        ride.Accept(Guid.NewGuid(), Now.AddMinutes(3));
        ride.SetOnTheWay(Now.AddMinutes(4));
        ride.SetArrived(Now.AddMinutes(5));
        ride.StartService(Now.AddMinutes(6));
        ride.Finish(123_456, Now.AddMinutes(7));

        var action = () => ride.Cancel("late cancel", Guid.NewGuid(), Now.AddMinutes(8));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void RegisterPayment_ShouldThrow_WhenRideIsNotFinished()
    {
        var ride = CreateRide();
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));

        var action = () => ride.RegisterPayment(
            Guid.NewGuid(),
            PaymentMethod.Pix,
            65_000,
            ride.RiderAccountId,
            "Pagamento combinado offline",
            null,
            Now.AddMinutes(3));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void RegisterPayment_ShouldThrow_WhenActorIsNotParticipant()
    {
        var ride = CreateFinishedRide();

        var action = () => ride.RegisterPayment(
            Guid.NewGuid(),
            PaymentMethod.Cash,
            65_000,
            Guid.NewGuid(),
            "Pagamento em dinheiro",
            null,
            Now.AddMinutes(8));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void RegisterPayment_ShouldCreateDeclaredPayment_WhenRideIsFinishedAndActorIsParticipant()
    {
        var ride = CreateFinishedRide();

        var payment = ride.RegisterPayment(
            Guid.NewGuid(),
            PaymentMethod.CardExternal,
            65_000,
            ride.DriverAccountId!.Value,
            "Cartao na maquininha do motorista",
            "[\"https://cdn.guinchei.local/evidencias/recibo.jpg\"]",
            Now.AddMinutes(8));

        payment.Status.Should().Be(PaymentStatus.Declared);
        payment.Method.Should().Be(PaymentMethod.CardExternal);
        payment.AmountCents.Should().Be(65_000);
    }

    [Fact]
    public void ConfirmPayment_ShouldThrow_WhenActorIsNotRider()
    {
        var ride = CreateFinishedRide();
        var payment = ride.RegisterPayment(
            Guid.NewGuid(),
            PaymentMethod.Pix,
            65_000,
            ride.DriverAccountId!.Value,
            null,
            null,
            Now.AddMinutes(8));

        var action = () => ride.ConfirmPayment(payment, ride.DriverAccountId!.Value, Now.AddMinutes(9));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void ConfirmPayment_ShouldMarkAsConfirmed_WhenRiderConfirms()
    {
        var ride = CreateFinishedRide();
        var payment = ride.RegisterPayment(
            Guid.NewGuid(),
            PaymentMethod.Pix,
            65_000,
            ride.DriverAccountId!.Value,
            null,
            null,
            Now.AddMinutes(8));

        ride.ConfirmPayment(payment, ride.RiderAccountId, Now.AddMinutes(9));

        payment.Status.Should().Be(PaymentStatus.Confirmed);
        payment.ConfirmedByAccountId.Should().Be(ride.RiderAccountId);
        payment.ConfirmedAt.Should().Be(Now.AddMinutes(9));
    }

    private static Ride CreateRide(string pricingBreakdown = "{}", long estimatedPriceCents = 65_000)
    {
        return Ride.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new GeoPoint(-23.5505, -46.6333),
            new GeoPoint(-23.5610, -46.6550),
            12.5m,
            30,
            estimatedPriceCents,
            1,
            pricingBreakdown,
            Now);
    }

    private static Ride CreateFinishedRide()
    {
        var ride = CreateRide();
        ride.StartDispatch(Now.AddMinutes(1));
        ride.SetAwaitingDriverAccept(Now.AddMinutes(2));
        ride.Accept(Guid.NewGuid(), Now.AddMinutes(3));
        ride.SetOnTheWay(Now.AddMinutes(4));
        ride.SetArrived(Now.AddMinutes(5));
        ride.StartService(Now.AddMinutes(6));
        ride.Finish(65_000, Now.AddMinutes(7));
        return ride;
    }
}
