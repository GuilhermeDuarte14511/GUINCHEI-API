using FluentValidation;

namespace Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingModifier;

public sealed class DeactivatePricingModifierCommandValidator : AbstractValidator<DeactivatePricingModifierCommand>
{
    public DeactivatePricingModifierCommandValidator()
    {
        RuleFor(command => command.ModifierId).NotEmpty();
    }
}
