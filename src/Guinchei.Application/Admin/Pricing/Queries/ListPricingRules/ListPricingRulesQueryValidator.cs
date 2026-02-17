using FluentValidation;

namespace Guinchei.Application.Admin.Pricing.Queries.ListPricingRules;

public sealed class ListPricingRulesQueryValidator : AbstractValidator<ListPricingRulesQuery>
{
    public ListPricingRulesQueryValidator()
    {
        RuleFor(query => query.RegionId)
            .Must(regionId => !regionId.HasValue || regionId.Value != Guid.Empty)
            .WithMessage("RegionId must be a valid GUID.");

        RuleFor(query => query.TowServiceTypeId)
            .Must(towServiceTypeId => !towServiceTypeId.HasValue || towServiceTypeId.Value != Guid.Empty)
            .WithMessage("TowServiceTypeId must be a valid GUID.");
    }
}
