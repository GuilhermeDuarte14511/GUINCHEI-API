using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Models;

public sealed record FuelPriceDto(
    Guid Id,
    Guid RegionId,
    FuelType FuelType,
    long PriceCentsPerLiter,
    bool IsActive,
    int Version,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo)
{
    public static FuelPriceDto FromEntity(FuelPrice fuelPrice)
    {
        return new FuelPriceDto(
            fuelPrice.Id,
            fuelPrice.RegionId,
            fuelPrice.FuelType,
            fuelPrice.PriceCentsPerLiter,
            fuelPrice.IsActive,
            fuelPrice.Version,
            fuelPrice.EffectiveFrom,
            fuelPrice.EffectiveTo);
    }
}
