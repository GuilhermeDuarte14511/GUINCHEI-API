using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdateFuelPrice;

public sealed record UpdateFuelPriceCommand(
    Guid RegionId,
    FuelType FuelType,
    long PriceCentsPerLiter);
