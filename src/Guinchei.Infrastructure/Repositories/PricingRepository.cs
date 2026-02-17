using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Pricing;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Infrastructure.Repositories;

public sealed class PricingRepository : IPricingRuleRepository
{
    private readonly GuincheiDbContext _dbContext;

    public PricingRepository(GuincheiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PricingRule?> GetActiveRuleAsync(Guid regionId, Guid towServiceTypeId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        return await _dbContext.PricingRules
            .Where(entity => entity.RegionId == regionId)
            .Where(entity => entity.TowServiceTypeId == towServiceTypeId)
            .Where(entity => entity.IsActive)
            .Where(entity => entity.EffectiveFrom <= now)
            .Where(entity => !entity.EffectiveTo.HasValue || entity.EffectiveTo > now)
            .OrderByDescending(entity => entity.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PricingRule?> GetRuleByIdAsync(Guid pricingRuleId, CancellationToken cancellationToken)
    {
        return await _dbContext.PricingRules.SingleOrDefaultAsync(entity => entity.Id == pricingRuleId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<PricingRule>> ListRulesAsync(
        Guid? regionId,
        Guid? towServiceTypeId,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.PricingRules.AsQueryable();

        if (regionId.HasValue)
        {
            query = query.Where(entity => entity.RegionId == regionId.Value);
        }

        if (towServiceTypeId.HasValue)
        {
            query = query.Where(entity => entity.TowServiceTypeId == towServiceTypeId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(entity => entity.IsActive);
        }

        return await query
            .OrderBy(entity => entity.RegionId)
            .ThenBy(entity => entity.TowServiceTypeId)
            .ThenByDescending(entity => entity.Version)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<int> GetLatestRuleVersionAsync(Guid regionId, Guid towServiceTypeId, CancellationToken cancellationToken)
    {
        return await _dbContext.PricingRules
            .Where(entity => entity.RegionId == regionId)
            .Where(entity => entity.TowServiceTypeId == towServiceTypeId)
            .Select(entity => (int?)entity.Version)
            .MaxAsync(cancellationToken) ?? 0;
    }

    public async Task AddRuleAsync(PricingRule rule, CancellationToken cancellationToken)
    {
        await _dbContext.PricingRules.AddAsync(rule, cancellationToken);
    }

    public Task UpdateRuleAsync(PricingRule rule, CancellationToken cancellationToken)
    {
        _dbContext.PricingRules.Update(rule);
        return Task.CompletedTask;
    }

    public async Task<FuelPrice?> GetActiveFuelPriceAsync(Guid regionId, FuelType fuelType, DateTimeOffset now, CancellationToken cancellationToken)
    {
        return await _dbContext.FuelPrices
            .Where(entity => entity.RegionId == regionId)
            .Where(entity => entity.FuelType == fuelType)
            .Where(entity => entity.IsActive)
            .Where(entity => entity.EffectiveFrom <= now)
            .Where(entity => !entity.EffectiveTo.HasValue || entity.EffectiveTo > now)
            .OrderByDescending(entity => entity.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<FuelPrice>> ListFuelPricesAsync(
        Guid? regionId,
        FuelType? fuelType,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.FuelPrices.AsQueryable();

        if (regionId.HasValue)
        {
            query = query.Where(entity => entity.RegionId == regionId.Value);
        }

        if (fuelType.HasValue)
        {
            query = query.Where(entity => entity.FuelType == fuelType.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(entity => entity.IsActive);
        }

        return await query
            .OrderBy(entity => entity.RegionId)
            .ThenBy(entity => entity.FuelType)
            .ThenByDescending(entity => entity.Version)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<int> GetLatestFuelPriceVersionAsync(Guid regionId, FuelType fuelType, CancellationToken cancellationToken)
    {
        return await _dbContext.FuelPrices
            .Where(entity => entity.RegionId == regionId)
            .Where(entity => entity.FuelType == fuelType)
            .Select(entity => (int?)entity.Version)
            .MaxAsync(cancellationToken) ?? 0;
    }

    public async Task AddFuelPriceAsync(FuelPrice fuelPrice, CancellationToken cancellationToken)
    {
        await _dbContext.FuelPrices.AddAsync(fuelPrice, cancellationToken);
    }

    public Task UpdateFuelPriceAsync(FuelPrice fuelPrice, CancellationToken cancellationToken)
    {
        _dbContext.FuelPrices.Update(fuelPrice);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyCollection<PricingModifier>> ListActiveModifiersAsync(Guid regionId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        return await _dbContext.PricingModifiers
            .Where(entity => entity.RegionId == regionId)
            .Where(entity => entity.IsActive)
            .Where(entity => entity.EffectiveFrom <= now)
            .Where(entity => !entity.EffectiveTo.HasValue || entity.EffectiveTo > now)
            .OrderBy(entity => entity.Priority)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<PricingModifier?> GetModifierByIdAsync(Guid modifierId, CancellationToken cancellationToken)
    {
        return await _dbContext.PricingModifiers.SingleOrDefaultAsync(entity => entity.Id == modifierId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<PricingModifier>> ListModifiersAsync(Guid regionId, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = _dbContext.PricingModifiers
            .Where(entity => entity.RegionId == regionId);

        if (!includeInactive)
        {
            query = query.Where(entity => entity.IsActive);
        }

        return await query
            .OrderBy(entity => entity.Priority)
            .ThenBy(entity => entity.Code)
            .ToArrayAsync(cancellationToken);
    }

    public async Task AddModifierAsync(PricingModifier modifier, CancellationToken cancellationToken)
    {
        await _dbContext.PricingModifiers.AddAsync(modifier, cancellationToken);
    }

    public Task UpdateModifierAsync(PricingModifier modifier, CancellationToken cancellationToken)
    {
        _dbContext.PricingModifiers.Update(modifier);
        return Task.CompletedTask;
    }

    public async Task<Region?> GetRegionByCodeAsync(string regionCode, CancellationToken cancellationToken)
    {
        var normalizedRegionCode = regionCode.Trim().ToUpperInvariant();

        return await _dbContext.Regions
            .SingleOrDefaultAsync(entity => entity.Code == normalizedRegionCode, cancellationToken);
    }

    public async Task<Region?> GetRegionByIdAsync(Guid regionId, CancellationToken cancellationToken)
    {
        return await _dbContext.Regions.SingleOrDefaultAsync(entity => entity.Id == regionId, cancellationToken);
    }

    public async Task<Region?> GetDefaultRegionAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Regions.SingleOrDefaultAsync(entity => entity.IsDefault, cancellationToken);
    }

    public async Task<TowServiceType?> GetTowServiceTypeByCodeAsync(string serviceTypeCode, CancellationToken cancellationToken)
    {
        var normalizedCode = serviceTypeCode.Trim().ToUpperInvariant();

        return await _dbContext.TowServiceTypes
            .SingleOrDefaultAsync(entity => entity.Code == normalizedCode, cancellationToken);
    }

    public async Task<TowServiceType?> GetTowServiceTypeByIdAsync(Guid towServiceTypeId, CancellationToken cancellationToken)
    {
        return await _dbContext.TowServiceTypes.SingleOrDefaultAsync(entity => entity.Id == towServiceTypeId, cancellationToken);
    }
}
