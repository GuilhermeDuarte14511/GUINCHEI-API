using FluentValidation;

namespace Guinchei.Application.Admin.Pricing.Queries.ListFuelPrices;

public sealed class ListFuelPricesQueryValidator : AbstractValidator<ListFuelPricesQuery>
{
    public ListFuelPricesQueryValidator()
    {
        RuleFor(query => query.RegionId)
            .Must(regionId => !regionId.HasValue || regionId.Value != Guid.Empty)
            .WithMessage("RegionId must be a valid GUID.");
    }
}
