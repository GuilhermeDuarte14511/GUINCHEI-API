using FluentValidation;

namespace Guinchei.Application.Rides.Commands.CancelRide;

public sealed class CancelRideCommandValidator : AbstractValidator<CancelRideCommand>
{
    public CancelRideCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(300);
    }
}

