using FluentValidation;

namespace Guinchei.Application.Payments.Commands.ConfirmRidePayment;

public sealed class ConfirmRidePaymentCommandValidator : AbstractValidator<ConfirmRidePaymentCommand>
{
    public ConfirmRidePaymentCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.ConfirmedByAccountId).NotEmpty();
    }
}
