using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Models;

public sealed record PricingModifierDto(
    Guid Id,
    Guid RegionId,
    string Code,
    ModifierType Type,
    long? AmountCents,
    decimal? Percent,
    int Priority,
    bool IsActive,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo)
{
    public static PricingModifierDto FromEntity(PricingModifier modifier)
    {
        return new PricingModifierDto(
            modifier.Id,
            modifier.RegionId,
            modifier.Code,
            modifier.Type,
            modifier.AmountCents,
            modifier.Percent,
            modifier.Priority,
            modifier.IsActive,
            modifier.EffectiveFrom,
            modifier.EffectiveTo);
    }
}
