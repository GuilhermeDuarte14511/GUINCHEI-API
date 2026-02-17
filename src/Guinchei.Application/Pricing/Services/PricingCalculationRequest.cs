using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Pricing.Services;

public sealed record PricingCalculationRequest(
    decimal DistanceKm,
    decimal SurgeMultiplier,
    PricingRule Rule,
    long FuelPriceCentsPerLiter,
    IReadOnlyCollection<PricingModifier> Modifiers,
    IReadOnlyCollection<string> RequestedModifierCodes);

