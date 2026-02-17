using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Pricing.Services;

public sealed class PricingCalculator : IPricingCalculator
{
    public PriceBreakdown Calculate(PricingCalculationRequest request)
    {
        if (request.DistanceKm <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.DistanceKm));
        }

        var fuelCostPerKmCents = request.FuelPriceCentsPerLiter / request.Rule.KmPerLiter;

        decimal costPerKmCents;
        if (request.Rule.StrategyType == PricingStrategyType.FuelBased)
        {
            costPerKmCents = fuelCostPerKmCents * request.Rule.OperationalMultiplier;
        }
        else
        {
            costPerKmCents = request.Rule.FixedPerKmCents ?? throw new InvalidOperationException("Fixed per km cents was not set.");
        }

        var billableKm = Math.Max(request.DistanceKm - request.Rule.IncludedKm, 0);
        var variableCostCents = billableKm * costPerKmCents;

        var priceBeforeModifiers = request.Rule.StartFeeCents + RoundToCents(variableCostCents);
        var runningPrice = priceBeforeModifiers;

        var requestedModifierCodes = new HashSet<string>(request.RequestedModifierCodes.Select(code => code.Trim().ToUpperInvariant()));
        var applyRequestedModifiers = requestedModifierCodes.Count > 0;

        var applicableModifiers = request.Modifiers
            .Where(modifier => modifier.IsActive)
            .Where(modifier => applyRequestedModifiers && requestedModifierCodes.Contains(modifier.Code))
            .OrderBy(modifier => modifier.Priority)
            .ToArray();

        var appliedModifiers = new List<AppliedModifierBreakdown>(applicableModifiers.Length);

        foreach (var modifier in applicableModifiers)
        {
            long delta;
            if (modifier.Type == ModifierType.Fixed)
            {
                delta = modifier.AmountCents ?? 0;
            }
            else
            {
                delta = RoundToCents(runningPrice * ((modifier.Percent ?? 0) / 100m));
            }

            runningPrice += delta;
            appliedModifiers.Add(new AppliedModifierBreakdown(modifier.Code, modifier.Type, modifier.Priority, delta));
        }

        var clampedSurge = Math.Clamp(request.SurgeMultiplier, request.Rule.SurgeMin, request.Rule.SurgeMax);
        var priceAfterSurge = RoundToCents(runningPrice * clampedSurge);

        var boundedPrice = priceAfterSurge;
        if (request.Rule.MinTotalCents.HasValue)
        {
            boundedPrice = Math.Max(boundedPrice, request.Rule.MinTotalCents.Value);
        }

        if (request.Rule.MaxTotalCents.HasValue)
        {
            boundedPrice = Math.Min(boundedPrice, request.Rule.MaxTotalCents.Value);
        }

        return new PriceBreakdown
        {
            DistanceKm = request.DistanceKm,
            StartFeeCents = request.Rule.StartFeeCents,
            IncludedKm = request.Rule.IncludedKm,
            BillableKm = billableKm,
            FuelCostPerKmCents = Math.Round(fuelCostPerKmCents, 2, MidpointRounding.AwayFromZero),
            CostPerKmCents = Math.Round(costPerKmCents, 2, MidpointRounding.AwayFromZero),
            BasePriceCents = priceBeforeModifiers,
            AppliedModifiers = appliedModifiers,
            PriceAfterModifiersCents = runningPrice,
            RequestedSurgeMultiplier = request.SurgeMultiplier,
            AppliedSurgeMultiplier = clampedSurge,
            PriceAfterSurgeCents = priceAfterSurge,
            MinTotalCents = request.Rule.MinTotalCents,
            MaxTotalCents = request.Rule.MaxTotalCents,
            FinalPriceCents = boundedPrice
        };
    }

    private static long RoundToCents(decimal value)
    {
        return (long)Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }
}

