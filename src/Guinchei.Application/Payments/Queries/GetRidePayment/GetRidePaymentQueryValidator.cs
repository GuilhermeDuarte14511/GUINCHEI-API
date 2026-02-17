using FluentValidation;

namespace Guinchei.Application.Payments.Queries.GetRidePayment;

public sealed class GetRidePaymentQueryValidator : AbstractValidator<GetRidePaymentQuery>
{
    public GetRidePaymentQueryValidator()
    {
        RuleFor(query => query.RideId).NotEmpty();
        RuleFor(query => query.RequestedByAccountId).NotEmpty();
    }
}
