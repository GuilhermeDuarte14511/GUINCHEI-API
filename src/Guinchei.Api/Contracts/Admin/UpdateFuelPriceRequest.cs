using Guinchei.Domain.Pricing;

namespace Guinchei.Api.Contracts.Admin;

public sealed record UpdateFuelPriceRequest(
    Guid RegionId,
    FuelType FuelType,
    long PriceCentsPerLiter);
