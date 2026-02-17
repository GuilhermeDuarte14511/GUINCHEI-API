using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingModifier;

public sealed class DeactivatePricingModifierHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<DeactivatePricingModifierCommand> _validator;

    public DeactivatePricingModifierHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<DeactivatePricingModifierCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PricingModifierDto> ExecuteAsync(DeactivatePricingModifierCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var modifier = await _pricingRuleRepository.GetModifierByIdAsync(command.ModifierId, cancellationToken);
        if (modifier is null)
        {
            throw new NotFoundException($"Pricing modifier '{command.ModifierId}' was not found.");
        }

        if (!modifier.IsActive)
        {
            return PricingModifierDto.FromEntity(modifier);
        }

        modifier.Disable(_dateTimeProvider.UtcNow);
        await _pricingRuleRepository.UpdateModifierAsync(modifier, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PricingModifierDto.FromEntity(modifier);
    }
}
