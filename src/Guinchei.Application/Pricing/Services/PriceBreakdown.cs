using System.Text.Json;

namespace Guinchei.Application.Pricing.Services;

public sealed class PriceBreakdown
{
    public required decimal DistanceKm { get; init; }

    public required long StartFeeCents { get; init; }

    public required decimal IncludedKm { get; init; }

    public required decimal BillableKm { get; init; }

    public required decimal FuelCostPerKmCents { get; init; }

    public required decimal CostPerKmCents { get; init; }

    public required long BasePriceCents { get; init; }

    public required IReadOnlyCollection<AppliedModifierBreakdown> AppliedModifiers { get; init; }

    public required long PriceAfterModifiersCents { get; init; }

    public required decimal RequestedSurgeMultiplier { get; init; }

    public required decimal AppliedSurgeMultiplier { get; init; }

    public required long PriceAfterSurgeCents { get; init; }

    public required long? MinTotalCents { get; init; }

    public required long? MaxTotalCents { get; init; }

    public required long FinalPriceCents { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this);
}

