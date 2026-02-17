using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.CreatePricingModifier;

public sealed class CreatePricingModifierHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreatePricingModifierCommand> _validator;

    public CreatePricingModifierHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreatePricingModifierCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PricingModifierDto> ExecuteAsync(CreatePricingModifierCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var region = await _pricingRuleRepository.GetRegionByIdAsync(command.RegionId, cancellationToken);
        if (region is null)
        {
            throw new NotFoundException($"Region '{command.RegionId}' was not found.");
        }

        var modifier = new PricingModifier(
            Guid.NewGuid(),
            command.RegionId,
            command.Code,
            command.Type,
            command.AmountCents,
            command.Percent,
            command.Priority,
            _dateTimeProvider.UtcNow);

        await _pricingRuleRepository.AddModifierAsync(modifier, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PricingModifierDto.FromEntity(modifier);
    }
}
