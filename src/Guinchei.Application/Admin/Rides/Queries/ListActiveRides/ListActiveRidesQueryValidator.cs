using FluentValidation;

namespace Guinchei.Application.Admin.Rides.Queries.ListActiveRides;

public sealed class ListActiveRidesQueryValidator : AbstractValidator<ListActiveRidesQuery>
{
    public ListActiveRidesQueryValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, 500);
    }
}
