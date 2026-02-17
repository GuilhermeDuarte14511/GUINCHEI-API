using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Common.Interfaces;

public interface IPricingRuleRepository
{
    Task<PricingRule?> GetActiveRuleAsync(Guid regionId, Guid towServiceTypeId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<PricingRule?> GetRuleByIdAsync(Guid pricingRuleId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<PricingRule>> ListRulesAsync(
        Guid? regionId,
        Guid? towServiceTypeId,
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<int> GetLatestRuleVersionAsync(Guid regionId, Guid towServiceTypeId, CancellationToken cancellationToken);

    Task AddRuleAsync(PricingRule rule, CancellationToken cancellationToken);

    Task UpdateRuleAsync(PricingRule rule, CancellationToken cancellationToken);

    Task<FuelPrice?> GetActiveFuelPriceAsync(Guid regionId, FuelType fuelType, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<FuelPrice>> ListFuelPricesAsync(
        Guid? regionId,
        FuelType? fuelType,
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<int> GetLatestFuelPriceVersionAsync(Guid regionId, FuelType fuelType, CancellationToken cancellationToken);

    Task AddFuelPriceAsync(FuelPrice fuelPrice, CancellationToken cancellationToken);

    Task UpdateFuelPriceAsync(FuelPrice fuelPrice, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<PricingModifier>> ListActiveModifiersAsync(Guid regionId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<PricingModifier?> GetModifierByIdAsync(Guid modifierId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<PricingModifier>> ListModifiersAsync(Guid regionId, bool includeInactive, CancellationToken cancellationToken);

    Task AddModifierAsync(PricingModifier modifier, CancellationToken cancellationToken);

    Task UpdateModifierAsync(PricingModifier modifier, CancellationToken cancellationToken);

    Task<Region?> GetRegionByCodeAsync(string regionCode, CancellationToken cancellationToken);

    Task<Region?> GetRegionByIdAsync(Guid regionId, CancellationToken cancellationToken);

    Task<Region?> GetDefaultRegionAsync(CancellationToken cancellationToken);

    Task<TowServiceType?> GetTowServiceTypeByCodeAsync(string serviceTypeCode, CancellationToken cancellationToken);

    Task<TowServiceType?> GetTowServiceTypeByIdAsync(Guid towServiceTypeId, CancellationToken cancellationToken);
}

