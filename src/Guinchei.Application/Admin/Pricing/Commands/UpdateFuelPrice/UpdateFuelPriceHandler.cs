using FluentValidation;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Admin.Pricing.Commands.UpdateFuelPrice;

public sealed class UpdateFuelPriceHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdateFuelPriceCommand> _validator;

    public UpdateFuelPriceHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IUnitOfWork unitOfWork,
        IValidator<UpdateFuelPriceCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<FuelPriceDto> ExecuteAsync(UpdateFuelPriceCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var region = await _pricingRuleRepository.GetRegionByIdAsync(command.RegionId, cancellationToken);
        if (region is null)
        {
            throw new NotFoundException($"Region '{command.RegionId}' was not found.");
        }

        var now = _dateTimeProvider.UtcNow;

        var activePrices = await _pricingRuleRepository.ListFuelPricesAsync(
            command.RegionId,
            command.FuelType,
            includeInactive: false,
            cancellationToken);

        foreach (var activePrice in activePrices)
        {
            activePrice.Disable(now);
            await _pricingRuleRepository.UpdateFuelPriceAsync(activePrice, cancellationToken);
        }

        var latestVersion = await _pricingRuleRepository.GetLatestFuelPriceVersionAsync(
            command.RegionId,
            command.FuelType,
            cancellationToken);

        var nextFuelPrice = new FuelPrice(
            Guid.NewGuid(),
            command.RegionId,
            command.FuelType,
            command.PriceCentsPerLiter,
            latestVersion + 1,
            now);

        await _pricingRuleRepository.AddFuelPriceAsync(nextFuelPrice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return FuelPriceDto.FromEntity(nextFuelPrice);
    }
}
