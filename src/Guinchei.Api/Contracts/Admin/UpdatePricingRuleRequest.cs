using Guinchei.Domain.Pricing;

namespace Guinchei.Api.Contracts.Admin;

public sealed record UpdatePricingRuleRequest(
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
