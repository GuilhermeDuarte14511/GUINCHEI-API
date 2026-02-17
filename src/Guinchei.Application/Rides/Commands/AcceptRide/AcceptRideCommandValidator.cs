using FluentValidation;

namespace Guinchei.Application.Rides.Commands.AcceptRide;

public sealed class AcceptRideCommandValidator : AbstractValidator<AcceptRideCommand>
{
    public AcceptRideCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.DriverAccountId).NotEmpty();
    }
}

