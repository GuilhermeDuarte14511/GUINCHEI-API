using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingRule;

public sealed class DeactivatePricingRuleHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<DeactivatePricingRuleCommand> _validator;

    public DeactivatePricingRuleHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<DeactivatePricingRuleCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PricingRuleDto> ExecuteAsync(DeactivatePricingRuleCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var rule = await _pricingRuleRepository.GetRuleByIdAsync(command.PricingRuleId, cancellationToken);
        if (rule is null)
        {
            throw new NotFoundException($"Pricing rule '{command.PricingRuleId}' was not found.");
        }

        if (!rule.IsActive)
        {
            return PricingRuleDto.FromEntity(rule);
        }

        rule.Disable(_dateTimeProvider.UtcNow);
        await _pricingRuleRepository.UpdateRuleAsync(rule, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PricingRuleDto.FromEntity(rule);
    }
}
