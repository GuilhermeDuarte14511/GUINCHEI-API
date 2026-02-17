using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Admin.Pricing.Queries.ListFuelPrices;

public sealed class ListFuelPricesHandler
{
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IValidator<ListFuelPricesQuery> _validator;

    public ListFuelPricesHandler(
        IPricingRuleRepository pricingRuleRepository,
        IValidator<ListFuelPricesQuery> validator)
    {
        _pricingRuleRepository = pricingRuleRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<FuelPriceDto>> ExecuteAsync(ListFuelPricesQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var fuelPrices = await _pricingRuleRepository.ListFuelPricesAsync(
            query.RegionId,
            query.FuelType,
            query.IncludeInactive,
            cancellationToken);

        return fuelPrices.Select(FuelPriceDto.FromEntity).ToArray();
    }
}
