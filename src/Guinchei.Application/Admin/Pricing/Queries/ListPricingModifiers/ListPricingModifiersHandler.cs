using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Admin.Pricing.Queries.ListPricingModifiers;

public sealed class ListPricingModifiersHandler
{
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IValidator<ListPricingModifiersQuery> _validator;

    public ListPricingModifiersHandler(
        IPricingRuleRepository pricingRuleRepository,
        IValidator<ListPricingModifiersQuery> validator)
    {
        _pricingRuleRepository = pricingRuleRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<PricingModifierDto>> ExecuteAsync(ListPricingModifiersQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var modifiers = await _pricingRuleRepository.ListModifiersAsync(query.RegionId, query.IncludeInactive, cancellationToken);
        return modifiers.Select(PricingModifierDto.FromEntity).ToArray();
    }
}
