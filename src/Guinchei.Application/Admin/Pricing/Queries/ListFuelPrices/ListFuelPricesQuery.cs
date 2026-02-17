using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Queries.ListFuelPrices;

public sealed record ListFuelPricesQuery(
    Guid? RegionId,
    FuelType? FuelType,
    bool IncludeInactive = false);
