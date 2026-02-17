using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdatePricingModifier;

public sealed record UpdatePricingModifierCommand(
    Guid ModifierId,
    string Code,
    ModifierType Type,
    long? AmountCents,
    decimal? Percent,
    int Priority);
