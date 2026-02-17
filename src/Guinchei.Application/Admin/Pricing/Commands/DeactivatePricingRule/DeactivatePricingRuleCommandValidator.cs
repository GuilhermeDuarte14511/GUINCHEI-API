using FluentValidation;

namespace Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingRule;

public sealed class DeactivatePricingRuleCommandValidator : AbstractValidator<DeactivatePricingRuleCommand>
{
    public DeactivatePricingRuleCommandValidator()
    {
        RuleFor(command => command.PricingRuleId).NotEmpty();
    }
}
