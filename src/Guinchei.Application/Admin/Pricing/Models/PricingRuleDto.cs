using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Models;

public sealed record PricingRuleDto(
    Guid Id,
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
    decimal SurgeMax,
    bool IsActive,
    int Version,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo)
{
    public static PricingRuleDto FromEntity(PricingRule rule)
    {
        return new PricingRuleDto(
            rule.Id,
            rule.RegionId,
            rule.TowServiceTypeId,
            rule.StrategyType,
            rule.StartFeeCents,
            rule.IncludedKm,
            rule.KmPerLiter,
            rule.OperationalMultiplier,
            rule.FixedPerKmCents,
            rule.MinTotalCents,
            rule.MaxTotalCents,
            rule.SurgeMin,
            rule.SurgeMax,
            rule.IsActive,
            rule.Version,
            rule.EffectiveFrom,
            rule.EffectiveTo);
    }
}
