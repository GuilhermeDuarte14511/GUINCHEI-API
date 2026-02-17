using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.CreatePricingRule;

public sealed class CreatePricingRuleHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreatePricingRuleCommand> _validator;

    public CreatePricingRuleHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreatePricingRuleCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PricingRuleDto> ExecuteAsync(CreatePricingRuleCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var region = await _pricingRuleRepository.GetRegionByIdAsync(command.RegionId, cancellationToken);
        if (region is null)
        {
            throw new NotFoundException($"Region '{command.RegionId}' was not found.");
        }

        var towServiceType = await _pricingRuleRepository.GetTowServiceTypeByIdAsync(command.TowServiceTypeId, cancellationToken);
        if (towServiceType is null)
        {
            throw new NotFoundException($"Tow service type '{command.TowServiceTypeId}' was not found.");
        }

        var now = _dateTimeProvider.UtcNow;

        var activeRules = await _pricingRuleRepository.ListRulesAsync(
            command.RegionId,
            command.TowServiceTypeId,
            includeInactive: false,
            cancellationToken);

        foreach (var activeRule in activeRules)
        {
            activeRule.Disable(now);
            await _pricingRuleRepository.UpdateRuleAsync(activeRule, cancellationToken);
        }

        var latestVersion = await _pricingRuleRepository.GetLatestRuleVersionAsync(
            command.RegionId,
            command.TowServiceTypeId,
            cancellationToken);

        var rule = new PricingRule(
            Guid.NewGuid(),
            command.RegionId,
            command.TowServiceTypeId,
            command.StrategyType,
            command.StartFeeCents,
            command.IncludedKm,
            command.KmPerLiter,
            command.OperationalMultiplier,
            command.FixedPerKmCents,
            command.MinTotalCents,
            command.MaxTotalCents,
            command.SurgeMin,
            command.SurgeMax,
            latestVersion + 1,
            now);

        await _pricingRuleRepository.AddRuleAsync(rule, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PricingRuleDto.FromEntity(rule);
    }
}
