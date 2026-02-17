using Guinchei.Domain.Payments;

namespace Guinchei.Api.Contracts.Rides;

public sealed record RegisterPaymentRequest(
    PaymentMethod Method,
    long AmountCents,
    string? Notes,
    IReadOnlyCollection<string>? EvidenceUrls);
