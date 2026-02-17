using FluentValidation;

namespace Guinchei.Application.Rides.Commands.EstimateRide;

public sealed class EstimateRideCommandValidator : AbstractValidator<EstimateRideCommand>
{
    public EstimateRideCommandValidator()
    {
        RuleFor(command => command.OriginLatitude).InclusiveBetween(-90, 90);
        RuleFor(command => command.OriginLongitude).InclusiveBetween(-180, 180);
        RuleFor(command => command.DestinationLatitude).InclusiveBetween(-90, 90);
        RuleFor(command => command.DestinationLongitude).InclusiveBetween(-180, 180);
        RuleFor(command => command.ServiceTypeCode).NotEmpty();
        RuleFor(command => command.SurgeMultiplier)
            .GreaterThan(0)
            .When(command => command.SurgeMultiplier.HasValue);
    }
}

