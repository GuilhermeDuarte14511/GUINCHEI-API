using Guinchei.Domain.Payments;

namespace Guinchei.Application.Payments.Commands.RegisterRidePayment;

public sealed record RegisterRidePaymentCommand(
    Guid RideId,
    PaymentMethod Method,
    long AmountCents,
    string? Notes,
    IReadOnlyCollection<string>? EvidenceUrls,
    Guid RegisteredByAccountId);
