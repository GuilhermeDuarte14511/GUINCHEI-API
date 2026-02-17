using FluentAssertions;
using Guinchei.Application.Pricing.Services;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Tests;

public sealed class PricingCalculatorTests
{
    private readonly PricingCalculator _calculator = new();
    private readonly DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Calculate_ShouldUseFuelBasedFormula()
    {
        var rule = CreateRule(startFeeCents: 10_000, includedKm: 5m, kmPerLiter: 5m, operationalMultiplier: 2m);

        var breakdown = _calculator.Calculate(new PricingCalculationRequest(
            DistanceKm: 20m,
            SurgeMultiplier: 1m,
            Rule: rule,
            FuelPriceCentsPerLiter: 620,
            Modifiers: [],
            RequestedModifierCodes: []));

        breakdown.BillableKm.Should().Be(15m);
        breakdown.BasePriceCents.Should().Be(13_720);
        breakdown.FinalPriceCents.Should().Be(13_720);
    }

    [Fact]
    public void Calculate_ShouldApplyModifiersByPriority()
    {
        var rule = CreateRule(startFeeCents: 10_000, includedKm: 1m, kmPerLiter: 5m, operationalMultiplier: 2m);

        var modifiers = new[]
        {
            new PricingModifier(Guid.NewGuid(), Guid.NewGuid(), "FIXED", ModifierType.Fixed, 1_000, null, 10, _now),
            new PricingModifier(Guid.NewGuid(), Guid.NewGuid(), "PERCENT", ModifierType.Percent, null, 10m, 20, _now)
        };

        var breakdown = _calculator.Calculate(new PricingCalculationRequest(
            DistanceKm: 1m,
            SurgeMultiplier: 1m,
            Rule: rule,
            FuelPriceCentsPerLiter: 620,
            Modifiers: modifiers,
            RequestedModifierCodes: ["FIXED", "PERCENT"]));

        breakdown.BasePriceCents.Should().Be(10_000);
        breakdown.PriceAfterModifiersCents.Should().Be(12_100);
        breakdown.FinalPriceCents.Should().Be(12_100);
    }

    [Fact]
    public void Calculate_ShouldIgnoreModifiers_WhenNoModifierWasRequested()
    {
        var rule = CreateRule(startFeeCents: 10_000, includedKm: 0m, kmPerLiter: 5m, operationalMultiplier: 2m);

        var modifiers = new[]
        {
            new PricingModifier(Guid.NewGuid(), Guid.NewGuid(), "NIGHT", ModifierType.Percent, null, 15m, 10, _now),
            new PricingModifier(Guid.NewGuid(), Guid.NewGuid(), "WEEKEND", ModifierType.Percent, null, 10m, 20, _now)
        };

        var breakdown = _calculator.Calculate(new PricingCalculationRequest(
            DistanceKm: 10m,
            SurgeMultiplier: 1m,
            Rule: rule,
            FuelPriceCentsPerLiter: 620,
            Modifiers: modifiers,
            RequestedModifierCodes: []));

        breakdown.AppliedModifiers.Should().BeEmpty();
        breakdown.BasePriceCents.Should().Be(12_480);
        breakdown.FinalPriceCents.Should().Be(12_480);
    }

    [Fact]
    public void Calculate_ShouldRespectMinTotal()
    {
        var rule = CreateRule(
            startFeeCents: 1_000,
            includedKm: 20m,
            kmPerLiter: 5m,
            operationalMultiplier: 2m,
            minTotalCents: 5_000,
            maxTotalCents: null);

        var breakdown = _calculator.Calculate(new PricingCalculationRequest(
            DistanceKm: 5m,
            SurgeMultiplier: 1m,
            Rule: rule,
            FuelPriceCentsPerLiter: 620,
            Modifiers: [],
            RequestedModifierCodes: []));

        breakdown.BasePriceCents.Should().Be(1_000);
        breakdown.FinalPriceCents.Should().Be(5_000);
    }

    [Fact]
    public void Calculate_ShouldRespectMaxTotal()
    {
        var rule = CreateRule(
            startFeeCents: 10_000,
            includedKm: 0m,
            kmPerLiter: 5m,
            operationalMultiplier: 2m,
            minTotalCents: null,
            maxTotalCents: 15_000,
            surgeMin: 1m,
            surgeMax: 2m);

        var breakdown = _calculator.Calculate(new PricingCalculationRequest(
            DistanceKm: 10m,
            SurgeMultiplier: 2m,
            Rule: rule,
            FuelPriceCentsPerLiter: 620,
            Modifiers: [],
            RequestedModifierCodes: []));

        breakdown.PriceAfterSurgeCents.Should().Be(24_960);
        breakdown.FinalPriceCents.Should().Be(15_000);
    }

    [Fact]
    public void Calculate_ShouldClampSurgeMultiplier()
    {
        var rule = CreateRule(
            startFeeCents: 10_000,
            includedKm: 0m,
            kmPerLiter: 5m,
            operationalMultiplier: 2m,
            surgeMin: 1m,
            surgeMax: 1.5m);

        var breakdown = _calculator.Calculate(new PricingCalculationRequest(
            DistanceKm: 10m,
            SurgeMultiplier: 2m,
            Rule: rule,
            FuelPriceCentsPerLiter: 620,
            Modifiers: [],
            RequestedModifierCodes: []));

        breakdown.BasePriceCents.Should().Be(12_480);
        breakdown.AppliedSurgeMultiplier.Should().Be(1.5m);
        breakdown.FinalPriceCents.Should().Be(18_720);
    }

    private static PricingRule CreateRule(
        long startFeeCents,
        decimal includedKm,
        decimal kmPerLiter,
        decimal operationalMultiplier,
        long? minTotalCents = null,
        long? maxTotalCents = 500_000,
        decimal surgeMin = 1m,
        decimal surgeMax = 2m)
    {
        return new PricingRule(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            PricingStrategyType.FuelBased,
            startFeeCents,
            includedKm,
            kmPerLiter,
            operationalMultiplier,
            null,
            minTotalCents,
            maxTotalCents,
            surgeMin,
            surgeMax,
            1,
            DateTimeOffset.UtcNow);
    }
}
