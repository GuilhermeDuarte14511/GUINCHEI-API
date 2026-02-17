using Guinchei.Domain.Pricing;

namespace Guinchei.Api.Contracts.Admin;

public sealed record CreatePricingModifierRequest(
    Guid RegionId,
    string Code,
    ModifierType Type,
    long? AmountCents,
    decimal? Percent,
    int Priority);
