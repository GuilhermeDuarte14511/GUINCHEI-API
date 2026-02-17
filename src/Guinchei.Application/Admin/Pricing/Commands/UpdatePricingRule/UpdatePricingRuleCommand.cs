using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdatePricingRule;

public sealed record UpdatePricingRuleCommand(
    Guid PricingRuleId,
    Guid RegionId,
    Guid TowServiceTypeId,
    PricingStrategyType StrategyType,
    long StartFeeCents,
    decimal IncludedKm,
    decimal KmPerLiter,
    decimal OperationalMultiplier,
    long? FixedPerKmCents,
    long? MinTotalCents,
    long? MaxTotalCents,
    decimal SurgeMin,
    decimal SurgeMax);
