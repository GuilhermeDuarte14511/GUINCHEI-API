using Guinchei.Domain.Pricing;

namespace Guinchei.Api.Contracts.Admin;

public sealed record UpdatePricingModifierRequest(
    string Code,
    ModifierType Type,
    long? AmountCents,
    decimal? Percent,
    int Priority);
