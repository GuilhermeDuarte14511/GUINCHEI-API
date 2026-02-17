using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdatePricingModifier;

public sealed class UpdatePricingModifierHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdatePricingModifierCommand> _validator;

    public UpdatePricingModifierHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<UpdatePricingModifierCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PricingModifierDto> ExecuteAsync(UpdatePricingModifierCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var existingModifier = await _pricingRuleRepository.GetModifierByIdAsync(command.ModifierId, cancellationToken);
        if (existingModifier is null)
        {
            throw new NotFoundException($"Pricing modifier '{command.ModifierId}' was not found.");
        }

        var now = _dateTimeProvider.UtcNow;

        if (existingModifier.IsActive)
        {
            existingModifier.Disable(now);
            await _pricingRuleRepository.UpdateModifierAsync(existingModifier, cancellationToken);
        }

        var nextModifier = new PricingModifier(
            Guid.NewGuid(),
            existingModifier.RegionId,
            command.Code,
            command.Type,
            command.AmountCents,
            command.Percent,
            command.Priority,
            now);

        await _pricingRuleRepository.AddModifierAsync(nextModifier, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PricingModifierDto.FromEntity(nextModifier);
    }
}
