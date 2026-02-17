using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.CreatePricingModifier;

public sealed record CreatePricingModifierCommand(
    Guid RegionId,
    string Code,
    ModifierType Type,
    long? AmountCents,
    decimal? Percent,
    int Priority);
