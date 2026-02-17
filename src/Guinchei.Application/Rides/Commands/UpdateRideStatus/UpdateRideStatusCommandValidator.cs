using FluentValidation;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Commands.UpdateRideStatus;

public sealed class UpdateRideStatusCommandValidator : AbstractValidator<UpdateRideStatusCommand>
{
    public UpdateRideStatusCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.TargetStatus).IsInEnum();

        RuleFor(command => command.FinalPriceCents)
            .GreaterThanOrEqualTo(0)
            .When(command => command.TargetStatus == RideStatus.Finished && command.FinalPriceCents.HasValue);
    }
}

