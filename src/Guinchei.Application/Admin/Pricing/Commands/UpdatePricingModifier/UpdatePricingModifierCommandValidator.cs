using FluentValidation;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdatePricingModifier;

public sealed class UpdatePricingModifierCommandValidator : AbstractValidator<UpdatePricingModifierCommand>
{
    public UpdatePricingModifierCommandValidator()
    {
        RuleFor(command => command.ModifierId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(32);
        RuleFor(command => command.Priority).GreaterThanOrEqualTo(0);

        RuleFor(command => command.AmountCents)
            .NotNull()
            .NotEqual(0)
            .When(command => command.Type == ModifierType.Fixed);

        RuleFor(command => command.Percent)
            .NotNull()
            .NotEqual(0)
            .When(command => command.Type == ModifierType.Percent);
    }
}
