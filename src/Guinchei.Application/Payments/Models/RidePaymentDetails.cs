using Guinchei.Domain.Payments;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Payments.Models;

public sealed record RidePaymentDetails(
    Guid PaymentId,
    Guid RideId,
    PaymentMethod Method,
    PaymentStatus Status,
    long AmountCents,
    long EstimatedAmountCents,
    long FinalAmountCents,
    string? Notes,
    string? EvidenceJson,
    Guid? RegisteredByAccountId,
    Guid? ConfirmedByAccountId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt)
{
    public static RidePaymentDetails FromEntities(Ride ride, RidePayment payment)
    {
        return new RidePaymentDetails(
            payment.Id,
            payment.RideId,
            payment.Method,
            payment.Status,
            payment.AmountCents,
            ride.EstimatedPriceCents,
            ride.FinalPriceCents ?? ride.EstimatedPriceCents,
            payment.Notes,
            payment.EvidenceJson,
            payment.RegisteredByAccountId,
            payment.ConfirmedByAccountId,
            payment.CreatedAt,
            payment.ConfirmedAt);
    }
}
