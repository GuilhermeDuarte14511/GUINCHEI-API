using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdatePricingRule;

public sealed class UpdatePricingRuleHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdatePricingRuleCommand> _validator;

    public UpdatePricingRuleHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<UpdatePricingRuleCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PricingRuleDto> ExecuteAsync(UpdatePricingRuleCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var existingRule = await _pricingRuleRepository.GetRuleByIdAsync(command.PricingRuleId, cancellationToken);
        if (existingRule is null)
        {
            throw new NotFoundException($"Pricing rule '{command.PricingRuleId}' was not found.");
        }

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

        if (existingRule.IsActive)
        {
            existingRule.Disable(now);
            await _pricingRuleRepository.UpdateRuleAsync(existingRule, cancellationToken);
        }

        var activeRules = await _pricingRuleRepository.ListRulesAsync(
            command.RegionId,
            command.TowServiceTypeId,
            includeInactive: false,
            cancellationToken);

        foreach (var activeRule in activeRules.Where(rule => rule.Id != existingRule.Id))
        {
            activeRule.Disable(now);
            await _pricingRuleRepository.UpdateRuleAsync(activeRule, cancellationToken);
        }

        var latestVersion = await _pricingRuleRepository.GetLatestRuleVersionAsync(
            command.RegionId,
            command.TowServiceTypeId,
            cancellationToken);

        var nextRule = new PricingRule(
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

        await _pricingRuleRepository.AddRuleAsync(nextRule, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PricingRuleDto.FromEntity(nextRule);
    }
}
