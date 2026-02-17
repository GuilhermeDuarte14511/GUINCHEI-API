using FluentValidation;

namespace Guinchei.Application.Payments.Commands.RegisterRidePayment;

public sealed class RegisterRidePaymentCommandValidator : AbstractValidator<RegisterRidePaymentCommand>
{
    public RegisterRidePaymentCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.Method).IsInEnum();
        RuleFor(command => command.AmountCents).GreaterThanOrEqualTo(0);
        RuleFor(command => command.RegisteredByAccountId).NotEmpty();
        RuleFor(command => command.Notes).MaximumLength(1500);

        RuleForEach(command => command.EvidenceUrls)
            .MaximumLength(1000)
            .Must(value => Uri.IsWellFormedUriString(value, UriKind.Absolute))
            .WithMessage("Evidence URLs must be valid absolute URIs.");
    }
}
