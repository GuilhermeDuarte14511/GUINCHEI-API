using FluentValidation;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdateFuelPrice;

public sealed class UpdateFuelPriceCommandValidator : AbstractValidator<UpdateFuelPriceCommand>
{
    public UpdateFuelPriceCommandValidator()
    {
        RuleFor(command => command.RegionId).NotEmpty();
        RuleFor(command => command.PriceCentsPerLiter).GreaterThan(0);
    }
}
