using FluentValidation;

namespace Guinchei.Application.Rides.Commands.DeclineRide;

public sealed class DeclineRideCommandValidator : AbstractValidator<DeclineRideCommand>
{
    public DeclineRideCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.DriverAccountId).NotEmpty();
        RuleFor(command => command.Reason).MaximumLength(280);
    }
}
