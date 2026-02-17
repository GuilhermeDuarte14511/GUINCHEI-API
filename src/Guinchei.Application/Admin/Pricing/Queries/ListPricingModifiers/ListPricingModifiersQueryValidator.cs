using FluentValidation;

namespace Guinchei.Application.Admin.Pricing.Queries.ListPricingModifiers;

public sealed class ListPricingModifiersQueryValidator : AbstractValidator<ListPricingModifiersQuery>
{
    public ListPricingModifiersQueryValidator()
    {
        RuleFor(query => query.RegionId).NotEmpty();
    }
}
