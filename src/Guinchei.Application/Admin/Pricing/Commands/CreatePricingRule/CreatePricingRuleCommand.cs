using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.CreatePricingRule;

public sealed record CreatePricingRuleCommand(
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
