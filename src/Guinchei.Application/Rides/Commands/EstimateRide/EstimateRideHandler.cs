using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Pricing.Services;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Rides.Commands.EstimateRide;

public sealed class EstimateRideHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPricingRuleRepository _pricingRuleRepository;
    private readonly IRouteService _routeService;
    private readonly IPricingCalculator _pricingCalculator;
    private readonly IValidator<EstimateRideCommand> _validator;

    public EstimateRideHandler(
        IDateTimeProvider dateTimeProvider,
        IPricingRuleRepository pricingRuleRepository,
        IRouteService routeService,
        IPricingCalculator pricingCalculator,
        IValidator<EstimateRideCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _pricingRuleRepository = pricingRuleRepository;
        _routeService = routeService;
        _pricingCalculator = pricingCalculator;
        _validator = validator;
    }

    public async Task<EstimateRideResult> ExecuteAsync(EstimateRideCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var origin = new GeoPoint(command.OriginLatitude, command.OriginLongitude);
        var destination = new GeoPoint(command.DestinationLatitude, command.DestinationLongitude);

        var routeEstimate = await _routeService.EstimateRouteAsync(origin, destination, cancellationToken);
        var now = _dateTimeProvider.UtcNow;

        var towServiceType = await _pricingRuleRepository.GetTowServiceTypeByCodeAsync(command.ServiceTypeCode, cancellationToken);
        if (towServiceType is null)
        {
            throw new NotFoundException($"Tow service type '{command.ServiceTypeCode}' was not found.");
        }

        var region = string.IsNullOrWhiteSpace(command.RegionCode)
            ? await _pricingRuleRepository.GetDefaultRegionAsync(cancellationToken)
            : await _pricingRuleRepository.GetRegionByCodeAsync(command.RegionCode, cancellationToken);

        if (region is null)
        {
            throw new NotFoundException("Region was not found and there is no default region configured.");
        }

        var pricingRule = await _pricingRuleRepository.GetActiveRuleAsync(region.Id, towServiceType.Id, now, cancellationToken);
        if (pricingRule is null)
        {
            throw new NotFoundException("Active pricing rule was not found for this region and service type.");
        }

        var fuelPrice = await _pricingRuleRepository.GetActiveFuelPriceAsync(region.Id, FuelType.DieselS10, now, cancellationToken);
        if (fuelPrice is null)
        {
            throw new NotFoundException("Active Diesel S10 fuel price was not found for this region.");
        }

        var modifiers = await _pricingRuleRepository.ListActiveModifiersAsync(region.Id, now, cancellationToken);

        var breakdown = _pricingCalculator.Calculate(new PricingCalculationRequest(
            routeEstimate.DistanceKm,
            command.SurgeMultiplier ?? 1m,
            pricingRule,
            fuelPrice.PriceCentsPerLiter,
            modifiers,
            command.ModifierCodes ?? []));

        return new EstimateRideResult(
            region.Id,
            region.Code,
            towServiceType.Id,
            towServiceType.Code,
            routeEstimate.DistanceKm,
            routeEstimate.DurationMinutes,
            breakdown.FinalPriceCents,
            pricingRule.Version,
            breakdown);
    }
}
