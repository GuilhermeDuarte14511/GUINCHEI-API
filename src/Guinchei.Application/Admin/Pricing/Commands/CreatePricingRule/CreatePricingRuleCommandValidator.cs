using FluentValidation;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.CreatePricingRule;

public sealed class CreatePricingRuleCommandValidator : AbstractValidator<CreatePricingRuleCommand>
{
    public CreatePricingRuleCommandValidator()
    {
        RuleFor(command => command.RegionId).NotEmpty();
        RuleFor(command => command.TowServiceTypeId).NotEmpty();
        RuleFor(command => command.StartFeeCents).GreaterThanOrEqualTo(0);
        RuleFor(command => command.IncludedKm).GreaterThanOrEqualTo(0);
        RuleFor(command => command.KmPerLiter).GreaterThan(0);
        RuleFor(command => command.OperationalMultiplier).GreaterThan(0);
        RuleFor(command => command.SurgeMin).GreaterThan(0);
        RuleFor(command => command.SurgeMax).GreaterThanOrEqualTo(command => command.SurgeMin);
        RuleFor(command => command.FixedPerKmCents)
            .NotNull()
            .GreaterThan(0)
            .When(command => command.StrategyType == PricingStrategyType.FixedPerKm);
    }
}
