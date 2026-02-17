using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Pricing.Services;

public sealed record PricingContext(
    Guid RegionId,
    string RegionCode,
    Guid TowServiceTypeId,
    string TowServiceTypeCode,
    long FuelPriceCentsPerLiter,
    PricingRule PricingRule,
    IReadOnlyCollection<PricingModifier> Modifiers);

