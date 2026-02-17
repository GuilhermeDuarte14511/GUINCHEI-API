using FluentValidation;

namespace Guinchei.Application.Rides.Queries.GetRideById;

public sealed class GetRideByIdQueryValidator : AbstractValidator<GetRideByIdQuery>
{
    public GetRideByIdQueryValidator()
    {
        RuleFor(query => query.RideId).NotEmpty();
    }
}

