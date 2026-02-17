using Guinchei.Domain.Common;

namespace Guinchei.Domain.Payments;

public sealed class RidePayment
{
    public Guid Id { get; private set; }

    public Guid RideId { get; private set; }

    public PaymentMethod Method { get; private set; }

    public long AmountCents { get; private set; }

    public PaymentStatus Status { get; private set; }

    public string? Notes { get; private set; }

    public string? EvidenceJson { get; private set; }

    public Guid? RegisteredByAccountId { get; private set; }

    public Guid? ConfirmedByAccountId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ConfirmedAt { get; private set; }

    private RidePayment()
    {
    }

    public static RidePayment Declare(
        Guid id,
        Guid rideId,
        PaymentMethod method,
        long amountCents,
        Guid? registeredByAccountId,
        string? notes,
        string? evidenceJson,
        DateTimeOffset now)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Payment id is required.");
        }

        if (rideId == Guid.Empty)
        {
            throw new DomainException("Ride id is required.");
        }

        if (amountCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents));
        }

        return new RidePayment
        {
            Id = id,
            RideId = rideId,
            Method = method,
            AmountCents = amountCents,
            Status = PaymentStatus.Declared,
            Notes = NormalizeText(notes),
            EvidenceJson = NormalizeText(evidenceJson),
            RegisteredByAccountId = registeredByAccountId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Confirm(Guid confirmedByAccountId, DateTimeOffset now)
    {
        if (confirmedByAccountId == Guid.Empty)
        {
            throw new DomainException("Account id is required.");
        }

        if (Status == PaymentStatus.Confirmed)
        {
            return;
        }

        if (Status != PaymentStatus.Declared)
        {
            throw new DomainException("Only declared payments can be confirmed.");
        }

        Status = PaymentStatus.Confirmed;
        ConfirmedByAccountId = confirmedByAccountId;
        ConfirmedAt = now;
        UpdatedAt = now;
    }

    public void UpdateDetails(string? notes, string? evidenceJson, DateTimeOffset now)
    {
        Notes = NormalizeText(notes);
        EvidenceJson = NormalizeText(evidenceJson);
        UpdatedAt = now;
    }

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}
