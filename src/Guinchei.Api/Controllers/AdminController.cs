using Guinchei.Api.Authorization;
using Guinchei.Api.Contracts.Admin;
using Guinchei.Api.Extensions;
using Guinchei.Application.Accounts.Commands.UpdateDriverApproval;
using Guinchei.Application.Admin.Pricing.Commands.CreatePricingModifier;
using Guinchei.Application.Admin.Pricing.Commands.CreatePricingRule;
using Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingModifier;
using Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingRule;
using Guinchei.Application.Admin.Pricing.Commands.UpdateFuelPrice;
using Guinchei.Application.Admin.Pricing.Commands.UpdatePricingModifier;
using Guinchei.Application.Admin.Pricing.Commands.UpdatePricingRule;
using Guinchei.Application.Admin.Pricing.Models;
using Guinchei.Application.Admin.Pricing.Queries.ListFuelPrices;
using Guinchei.Application.Admin.Pricing.Queries.ListPricingModifiers;
using Guinchei.Application.Admin.Pricing.Queries.ListPricingRules;
using Guinchei.Application.Admin.Rides.Queries.ListActiveRides;
using Guinchei.Application.Rides.Queries.GetRideById;
using Guinchei.Domain.Pricing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Guinchei.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = PolicyNames.AdminOnly)]
public sealed class AdminController : ControllerBase
{
    private readonly CreatePricingModifierHandler _createPricingModifierHandler;
    private readonly CreatePricingRuleHandler _createPricingRuleHandler;
    private readonly DeactivatePricingModifierHandler _deactivatePricingModifierHandler;
    private readonly DeactivatePricingRuleHandler _deactivatePricingRuleHandler;
    private readonly GetRideByIdHandler _getRideByIdHandler;
    private readonly ListActiveRidesHandler _listActiveRidesHandler;
    private readonly ListFuelPricesHandler _listFuelPricesHandler;
    private readonly ListPricingModifiersHandler _listPricingModifiersHandler;
    private readonly ListPricingRulesHandler _listPricingRulesHandler;
    private readonly UpdateDriverApprovalHandler _updateDriverApprovalHandler;
    private readonly UpdateFuelPriceHandler _updateFuelPriceHandler;
    private readonly UpdatePricingModifierHandler _updatePricingModifierHandler;
    private readonly UpdatePricingRuleHandler _updatePricingRuleHandler;

    public AdminController(
        CreatePricingModifierHandler createPricingModifierHandler,
        CreatePricingRuleHandler createPricingRuleHandler,
        DeactivatePricingModifierHandler deactivatePricingModifierHandler,
        DeactivatePricingRuleHandler deactivatePricingRuleHandler,
        GetRideByIdHandler getRideByIdHandler,
        ListActiveRidesHandler listActiveRidesHandler,
        ListFuelPricesHandler listFuelPricesHandler,
        ListPricingModifiersHandler listPricingModifiersHandler,
        ListPricingRulesHandler listPricingRulesHandler,
        UpdateDriverApprovalHandler updateDriverApprovalHandler,
        UpdateFuelPriceHandler updateFuelPriceHandler,
        UpdatePricingModifierHandler updatePricingModifierHandler,
        UpdatePricingRuleHandler updatePricingRuleHandler)
    {
        _createPricingModifierHandler = createPricingModifierHandler;
        _createPricingRuleHandler = createPricingRuleHandler;
        _deactivatePricingModifierHandler = deactivatePricingModifierHandler;
        _deactivatePricingRuleHandler = deactivatePricingRuleHandler;
        _getRideByIdHandler = getRideByIdHandler;
        _listActiveRidesHandler = listActiveRidesHandler;
        _listFuelPricesHandler = listFuelPricesHandler;
        _listPricingModifiersHandler = listPricingModifiersHandler;
        _listPricingRulesHandler = listPricingRulesHandler;
        _updateDriverApprovalHandler = updateDriverApprovalHandler;
        _updateFuelPriceHandler = updateFuelPriceHandler;
        _updatePricingModifierHandler = updatePricingModifierHandler;
        _updatePricingRuleHandler = updatePricingRuleHandler;
    }

    [HttpPost("drivers/{accountId:guid}/approval")]
    [ProducesResponseType<UpdateDriverApprovalResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UpdateDriverApprovalResult>> UpdateDriverApprovalAsync(
        [FromRoute] Guid accountId,
        [FromBody] DriverApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var adminAccountId = User.GetRequiredAccountId();

        var result = await _updateDriverApprovalHandler.ExecuteAsync(
            new UpdateDriverApprovalCommand(accountId, request.ApprovalStatus, adminAccountId),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("pricing/rules")]
    [ProducesResponseType<IReadOnlyCollection<PricingRuleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<PricingRuleDto>>> ListPricingRulesAsync(
        [FromQuery] Guid? regionId,
        [FromQuery] Guid? towServiceTypeId,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        var result = await _listPricingRulesHandler.ExecuteAsync(
            new ListPricingRulesQuery(regionId, towServiceTypeId, includeInactive),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("pricing/rules")]
    [ProducesResponseType<PricingRuleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PricingRuleDto>> CreatePricingRuleAsync(
        [FromBody] CreatePricingRuleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _createPricingRuleHandler.ExecuteAsync(
            new CreatePricingRuleCommand(
                request.RegionId,
                request.TowServiceTypeId,
                request.StrategyType,
                request.StartFeeCents,
                request.IncludedKm,
                request.KmPerLiter,
                request.OperationalMultiplier,
                request.FixedPerKmCents,
                request.MinTotalCents,
                request.MaxTotalCents,
                request.SurgeMin,
                request.SurgeMax),
            cancellationToken);

        return CreatedAtAction(nameof(ListPricingRulesAsync), new { regionId = result.RegionId }, result);
    }

    [HttpPut("pricing/rules/{pricingRuleId:guid}")]
    [ProducesResponseType<PricingRuleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PricingRuleDto>> UpdatePricingRuleAsync(
        [FromRoute] Guid pricingRuleId,
        [FromBody] UpdatePricingRuleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _updatePricingRuleHandler.ExecuteAsync(
            new UpdatePricingRuleCommand(
                pricingRuleId,
                request.RegionId,
                request.TowServiceTypeId,
                request.StrategyType,
                request.StartFeeCents,
                request.IncludedKm,
                request.KmPerLiter,
                request.OperationalMultiplier,
                request.FixedPerKmCents,
                request.MinTotalCents,
                request.MaxTotalCents,
                request.SurgeMin,
                request.SurgeMax),
            cancellationToken);

        return Ok(result);
    }

    [HttpDelete("pricing/rules/{pricingRuleId:guid}")]
    [ProducesResponseType<PricingRuleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PricingRuleDto>> DeactivatePricingRuleAsync(
        [FromRoute] Guid pricingRuleId,
        CancellationToken cancellationToken)
    {
        var result = await _deactivatePricingRuleHandler.ExecuteAsync(
            new DeactivatePricingRuleCommand(pricingRuleId),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("pricing/modifiers")]
    [ProducesResponseType<IReadOnlyCollection<PricingModifierDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<PricingModifierDto>>> ListPricingModifiersAsync(
        [FromQuery] Guid regionId,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        var result = await _listPricingModifiersHandler.ExecuteAsync(
            new ListPricingModifiersQuery(regionId, includeInactive),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("pricing/modifiers")]
    [ProducesResponseType<PricingModifierDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PricingModifierDto>> CreatePricingModifierAsync(
        [FromBody] CreatePricingModifierRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _createPricingModifierHandler.ExecuteAsync(
            new CreatePricingModifierCommand(
                request.RegionId,
                request.Code,
                request.Type,
                request.AmountCents,
                request.Percent,
                request.Priority),
            cancellationToken);

        return CreatedAtAction(nameof(ListPricingModifiersAsync), new { regionId = result.RegionId }, result);
    }

    [HttpPut("pricing/modifiers/{modifierId:guid}")]
    [ProducesResponseType<PricingModifierDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PricingModifierDto>> UpdatePricingModifierAsync(
        [FromRoute] Guid modifierId,
        [FromBody] UpdatePricingModifierRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _updatePricingModifierHandler.ExecuteAsync(
            new UpdatePricingModifierCommand(
                modifierId,
                request.Code,
                request.Type,
                request.AmountCents,
                request.Percent,
                request.Priority),
            cancellationToken);

        return Ok(result);
    }

    [HttpDelete("pricing/modifiers/{modifierId:guid}")]
    [ProducesResponseType<PricingModifierDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PricingModifierDto>> DeactivatePricingModifierAsync(
        [FromRoute] Guid modifierId,
        CancellationToken cancellationToken)
    {
        var result = await _deactivatePricingModifierHandler.ExecuteAsync(
            new DeactivatePricingModifierCommand(modifierId),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("pricing/fuel-prices")]
    [ProducesResponseType<IReadOnlyCollection<FuelPriceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<FuelPriceDto>>> ListFuelPricesAsync(
        [FromQuery] Guid? regionId,
        [FromQuery] FuelType? fuelType,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        var result = await _listFuelPricesHandler.ExecuteAsync(
            new ListFuelPricesQuery(regionId, fuelType, includeInactive),
            cancellationToken);

        return Ok(result);
    }

    [HttpPut("pricing/fuel-prices")]
    [ProducesResponseType<FuelPriceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FuelPriceDto>> UpdateFuelPriceAsync(
        [FromBody] UpdateFuelPriceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _updateFuelPriceHandler.ExecuteAsync(
            new UpdateFuelPriceCommand(request.RegionId, request.FuelType, request.PriceCentsPerLiter),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("rides/active")]
    [ProducesResponseType<IReadOnlyCollection<ActiveRideDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ActiveRideDto>>> ListActiveRidesAsync(
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var result = await _listActiveRidesHandler.ExecuteAsync(new ListActiveRidesQuery(limit), cancellationToken);
        return Ok(result);
    }

    [HttpGet("rides/{rideId:guid}")]
    [ProducesResponseType<RideDetailsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RideDetailsDto>> GetRideByIdAsync([FromRoute] Guid rideId, CancellationToken cancellationToken)
    {
        var result = await _getRideByIdHandler.ExecuteAsync(new GetRideByIdQuery(rideId), cancellationToken);
        return Ok(result);
    }
}
