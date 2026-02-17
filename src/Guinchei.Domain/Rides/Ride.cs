using Guinchei.Domain.Common;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Rides.Events;
using NetTopologySuite.Geometries;

namespace Guinchei.Domain.Rides;

public sealed class Ride : AggregateRoot
{
    private Ride()
    {
    }

    public Guid Id { get; private set; }

    public Guid RiderAccountId { get; private set; }

    public Guid? DriverAccountId { get; private set; }

    public Guid TowServiceTypeId { get; private set; }

    public Guid? RegionId { get; private set; }

    public Point OriginPoint { get; private set; } = default!;

    public Point DestinationPoint { get; private set; } = default!;

    public RideStatus Status { get; private set; }

    public decimal EstimatedDistanceKm { get; private set; }

    public int EstimatedDurationMinutes { get; private set; }

    public long EstimatedPriceCents { get; private set; }

    public int PricingVersion { get; private set; }

    public string PricingBreakdownJson { get; private set; } = string.Empty;

    public long? FinalPriceCents { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? AcceptedAt { get; private set; }

    public DateTimeOffset? OnTheWayAt { get; private set; }

    public DateTimeOffset? ArrivedAt { get; private set; }

    public DateTimeOffset? ServiceStartedAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    public DateTimeOffset? CanceledAt { get; private set; }

    public DateTimeOffset? ExpiredAt { get; private set; }

    public Guid? CanceledByAccountId { get; private set; }

    public string? CancellationReason { get; private set; }

    public static Ride Create(
        Guid id,
        Guid riderAccountId,
        Guid towServiceTypeId,
        Guid? regionId,
        GeoPoint origin,
        GeoPoint destination,
        decimal estimatedDistanceKm,
        int estimatedDurationMinutes,
        long estimatedPriceCents,
        int pricingVersion,
        string pricingBreakdownJson,
        DateTimeOffset now)
    {
        if (estimatedDistanceKm <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(estimatedDistanceKm));
        }

        if (estimatedDurationMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(estimatedDurationMinutes));
        }

        if (estimatedPriceCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(estimatedPriceCents));
        }

        if (pricingVersion <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pricingVersion));
        }

        var ride = new Ride
        {
            Id = id,
            RiderAccountId = riderAccountId,
            TowServiceTypeId = towServiceTypeId,
            RegionId = regionId,
            OriginPoint = origin.ToPoint(),
            DestinationPoint = destination.ToPoint(),
            Status = RideStatus.Created,
            EstimatedDistanceKm = estimatedDistanceKm,
            EstimatedDurationMinutes = estimatedDurationMinutes,
            EstimatedPriceCents = estimatedPriceCents,
            PricingVersion = pricingVersion,
            PricingBreakdownJson = pricingBreakdownJson,
            CreatedAt = now,
            UpdatedAt = now
        };

        ride.AddDomainEvent(new RideCreatedDomainEvent(ride.Id, ride.RiderAccountId));
        return ride;
    }

    public void StartDispatch(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.Created], RideStatus.Dispatching);
        Status = RideStatus.Dispatching;
        Touch(now);
    }

    public void SetAwaitingDriverAccept(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.Dispatching], RideStatus.AwaitingDriverAccept);
        Status = RideStatus.AwaitingDriverAccept;
        Touch(now);
    }

    public void RefreshAwaitingDriverAccept(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.AwaitingDriverAccept], RideStatus.AwaitingDriverAccept);
        Touch(now);
    }

    public void Accept(Guid driverAccountId, DateTimeOffset now)
    {
        if (driverAccountId == Guid.Empty)
        {
            throw new DomainException("Driver account id is required.");
        }

        if (DriverAccountId.HasValue)
        {
            throw new DomainException("Ride is already accepted.");
        }

        EnsureCurrentStatus([RideStatus.Dispatching, RideStatus.AwaitingDriverAccept], RideStatus.Accepted);

        DriverAccountId = driverAccountId;
        Status = RideStatus.Accepted;
        AcceptedAt = now;
        Touch(now);

        AddDomainEvent(new RideAcceptedDomainEvent(Id, RiderAccountId, driverAccountId));
    }

    public void SetOnTheWay(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.Accepted], RideStatus.OnTheWay);
        Status = RideStatus.OnTheWay;
        OnTheWayAt = now;
        Touch(now);
    }

    public void SetArrived(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.OnTheWay], RideStatus.Arrived);
        Status = RideStatus.Arrived;
        ArrivedAt = now;
        Touch(now);
    }

    public void StartService(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.Arrived], RideStatus.InService);
        Status = RideStatus.InService;
        ServiceStartedAt = now;
        Touch(now);
    }

    public void Finish(long finalPriceCents, DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.InService], RideStatus.Finished);

        if (finalPriceCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(finalPriceCents));
        }

        Status = RideStatus.Finished;
        FinalPriceCents = finalPriceCents;
        FinishedAt = now;
        Touch(now);
    }

    public void Cancel(string reason, Guid? canceledByAccountId, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Cancellation reason is required.");
        }

        EnsureCurrentStatus(
            [
                RideStatus.Created,
                RideStatus.Dispatching,
                RideStatus.AwaitingDriverAccept,
                RideStatus.Accepted,
                RideStatus.OnTheWay,
                RideStatus.Arrived,
                RideStatus.InService
            ],
            RideStatus.Canceled);

        Status = RideStatus.Canceled;
        CancellationReason = reason.Trim();
        CanceledByAccountId = canceledByAccountId;
        CanceledAt = now;
        Touch(now);

        AddDomainEvent(new RideCanceledDomainEvent(Id, RiderAccountId, canceledByAccountId, CancellationReason));
    }

    public void Expire(DateTimeOffset now)
    {
        EnsureCurrentStatus([RideStatus.Dispatching, RideStatus.AwaitingDriverAccept], RideStatus.Expired);
        Status = RideStatus.Expired;
        ExpiredAt = now;
        Touch(now);
    }

    public RidePayment RegisterPayment(
        Guid paymentId,
        PaymentMethod method,
        long amountCents,
        Guid actorAccountId,
        string? notes,
        string? evidenceJson,
        DateTimeOffset now)
    {
        EnsurePaymentActionAllowed(actorAccountId);

        return RidePayment.Declare(
            paymentId,
            Id,
            method,
            amountCents,
            actorAccountId,
            notes,
            evidenceJson,
            now);
    }

    public void ConfirmPayment(RidePayment payment, Guid actorAccountId, DateTimeOffset now)
    {
        if (payment is null)
        {
            throw new DomainException("Payment is required.");
        }

        if (payment.RideId != Id)
        {
            throw new DomainException("Payment does not belong to this ride.");
        }

        if (Status != RideStatus.Finished)
        {
            throw new DomainException("Payments can only be managed after ride completion.");
        }

        if (actorAccountId != RiderAccountId)
        {
            throw new DomainException("Only the rider can confirm payment.");
        }

        payment.Confirm(actorAccountId, now);
    }

    public bool IsParticipant(Guid accountId)
    {
        if (accountId == Guid.Empty)
        {
            return false;
        }

        return accountId == RiderAccountId || (DriverAccountId.HasValue && accountId == DriverAccountId.Value);
    }

    public void TransitionTo(RideStatus targetStatus, DateTimeOffset now, Guid? actorAccountId = null, string? reason = null, long? finalPriceCents = null)
    {
        switch (targetStatus)
        {
            case RideStatus.Dispatching:
                StartDispatch(now);
                break;
            case RideStatus.AwaitingDriverAccept:
                SetAwaitingDriverAccept(now);
                break;
            case RideStatus.OnTheWay:
                SetOnTheWay(now);
                break;
            case RideStatus.Arrived:
                SetArrived(now);
                break;
            case RideStatus.InService:
                StartService(now);
                break;
            case RideStatus.Finished:
                Finish(finalPriceCents ?? FinalPriceCents ?? EstimatedPriceCents, now);
                break;
            case RideStatus.Canceled:
                Cancel(reason ?? "Canceled without reason", actorAccountId, now);
                break;
            case RideStatus.Expired:
                Expire(now);
                break;
            default:
                throw new DomainException($"Transition from {Status} to {targetStatus} is not supported through generic transition.");
        }
    }

    private void EnsureCurrentStatus(IReadOnlyCollection<RideStatus> allowedStatuses, RideStatus targetStatus)
    {
        if (!allowedStatuses.Contains(Status))
        {
            var allowed = string.Join(", ", allowedStatuses.Select(value => value.ToString()));
            throw new DomainException($"Cannot move ride from {Status} to {targetStatus}. Allowed current statuses: {allowed}.");
        }
    }

    private void EnsurePaymentActionAllowed(Guid actorAccountId)
    {
        if (Status != RideStatus.Finished)
        {
            throw new DomainException("Payments can only be managed after ride completion.");
        }

        if (!IsParticipant(actorAccountId))
        {
            throw new DomainException("Only ride participants can manage payments.");
        }
    }

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
    }
}
