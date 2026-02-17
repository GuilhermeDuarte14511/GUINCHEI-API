using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Admin.Pricing.Queries.ListPricingRules;

public sealed class ListPricingRulesHandler
{
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IValidator<ListPricingRulesQuery> _validator;

    public ListPricingRulesHandler(
        IPricingRuleRepository pricingRuleRepository,
        IValidator<ListPricingRulesQuery> validator)
    {
        _pricingRuleRepository = pricingRuleRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<PricingRuleDto>> ExecuteAsync(ListPricingRulesQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var rules = await _pricingRuleRepository.ListRulesAsync(
            query.RegionId,
            query.TowServiceTypeId,
            query.IncludeInactive,
            cancellationToken);

        return rules.Select(PricingRuleDto.FromEntity).ToArray();
    }
}
