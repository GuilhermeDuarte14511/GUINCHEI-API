using Guinchei.Application.Pricing.Services;

namespace Guinchei.Application.Rides.Commands.EstimateRide;

public sealed record EstimateRideResult(
    Guid RegionId,
    string RegionCode,
    Guid TowServiceTypeId,
    string TowServiceTypeCode,
    decimal DistanceKm,
    int DurationMinutes,
    long EstimatedPriceCents,
    int PricingVersion,
    PriceBreakdown Breakdown);

