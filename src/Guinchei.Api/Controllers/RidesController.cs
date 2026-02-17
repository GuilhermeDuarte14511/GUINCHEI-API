using Guinchei.Api.Authorization;
using Guinchei.Api.Contracts.Rides;
using Guinchei.Api.Extensions;
using Guinchei.Application.Payments.Commands.ConfirmRidePayment;
using Guinchei.Application.Payments.Commands.RegisterRidePayment;
using Guinchei.Application.Payments.Queries.GetRidePayment;
using Guinchei.Application.Ratings.Commands.CreateRating;
using Guinchei.Application.Rides.Commands.AcceptRide;
using Guinchei.Application.Rides.Commands.CancelRide;
using Guinchei.Application.Rides.Commands.CreateRide;
using Guinchei.Application.Rides.Commands.DeclineRide;
using Guinchei.Application.Rides.Commands.EstimateRide;
using Guinchei.Application.Rides.Commands.UpdateRideStatus;
using Guinchei.Application.Rides.Queries.GetRideById;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Guinchei.Api.Controllers;

[ApiController]
[Route("api/rides")]
public sealed class RidesController : ControllerBase
{
    private readonly AcceptRideHandler _acceptRideHandler;
    private readonly CancelRideHandler _cancelRideHandler;
    private readonly CreateRatingHandler _createRatingHandler;
    private readonly CreateRideHandler _createRideHandler;
    private readonly DeclineRideHandler _declineRideHandler;
    private readonly EstimateRideHandler _estimateRideHandler;
    private readonly GetRidePaymentHandler _getRidePaymentHandler;
    private readonly GetRideByIdHandler _getRideByIdHandler;
    private readonly ConfirmRidePaymentHandler _confirmRidePaymentHandler;
    private readonly RegisterRidePaymentHandler _registerRidePaymentHandler;
    private readonly UpdateRideStatusHandler _updateRideStatusHandler;

    public RidesController(
        AcceptRideHandler acceptRideHandler,
        CancelRideHandler cancelRideHandler,
        CreateRatingHandler createRatingHandler,
        CreateRideHandler createRideHandler,
        DeclineRideHandler declineRideHandler,
        EstimateRideHandler estimateRideHandler,
        GetRidePaymentHandler getRidePaymentHandler,
        GetRideByIdHandler getRideByIdHandler,
        ConfirmRidePaymentHandler confirmRidePaymentHandler,
        RegisterRidePaymentHandler registerRidePaymentHandler,
        UpdateRideStatusHandler updateRideStatusHandler)
    {
        _acceptRideHandler = acceptRideHandler;
        _cancelRideHandler = cancelRideHandler;
        _createRatingHandler = createRatingHandler;
        _createRideHandler = createRideHandler;
        _declineRideHandler = declineRideHandler;
        _estimateRideHandler = estimateRideHandler;
        _getRidePaymentHandler = getRidePaymentHandler;
        _getRideByIdHandler = getRideByIdHandler;
        _confirmRidePaymentHandler = confirmRidePaymentHandler;
        _registerRidePaymentHandler = registerRidePaymentHandler;
        _updateRideStatusHandler = updateRideStatusHandler;
    }

    [HttpPost("estimate")]
    [AllowAnonymous]
    [ProducesResponseType<EstimateRideResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EstimateRideResult>> EstimateAsync([FromBody] EstimateRideRequest request, CancellationToken cancellationToken)
    {
        var result = await _estimateRideHandler.ExecuteAsync(
            new EstimateRideCommand(
                request.OriginLatitude,
                request.OriginLongitude,
                request.DestinationLatitude,
                request.DestinationLongitude,
                request.ServiceTypeCode,
                request.RegionCode,
                request.SurgeMultiplier,
                request.ModifierCodes),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.RiderOnly)]
    [EnableRateLimiting("rider-create-ride")]
    [ProducesResponseType<CreateRideResult>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreateRideResult>> CreateAsync([FromBody] CreateRideRequest request, CancellationToken cancellationToken)
    {
        var riderAccountId = User.GetRequiredAccountId();

        var result = await _createRideHandler.ExecuteAsync(
            new CreateRideCommand(
                riderAccountId,
                request.OriginLatitude,
                request.OriginLongitude,
                request.DestinationLatitude,
                request.DestinationLongitude,
                request.ServiceTypeCode,
                request.RegionCode,
                request.SurgeMultiplier,
                request.ModifierCodes),
            cancellationToken);

        return CreatedAtAction(nameof(GetByIdAsync), new { id = result.RideId }, result);
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType<RideDetailsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RideDetailsDto>> GetByIdAsync([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var result = await _getRideByIdHandler.ExecuteAsync(new GetRideByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/accept")]
    [Authorize(Policy = PolicyNames.DriverOnly)]
    [ProducesResponseType<AcceptRideResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AcceptRideResult>> AcceptAsync([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var driverAccountId = User.GetRequiredAccountId();

        var result = await _acceptRideHandler.ExecuteAsync(new AcceptRideCommand(id, driverAccountId), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/decline")]
    [Authorize(Policy = PolicyNames.DriverOnly)]
    [ProducesResponseType<DeclineRideResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DeclineRideResult>> DeclineAsync(
        [FromRoute] Guid id,
        [FromBody] DeclineRideRequest? request,
        CancellationToken cancellationToken)
    {
        var driverAccountId = User.GetRequiredAccountId();

        var result = await _declineRideHandler.ExecuteAsync(
            new DeclineRideCommand(id, driverAccountId, request?.Reason),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.DriverOnly)]
    [ProducesResponseType<UpdateRideStatusResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UpdateRideStatusResult>> UpdateStatusAsync(
        [FromRoute] Guid id,
        [FromBody] UpdateRideStatusRequest request,
        CancellationToken cancellationToken)
    {
        var actorAccountId = User.GetRequiredAccountId();

        var result = await _updateRideStatusHandler.ExecuteAsync(
            new UpdateRideStatusCommand(id, request.Status, actorAccountId, request.Reason, request.FinalPriceCents),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize]
    [ProducesResponseType<CancelRideResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CancelRideResult>> CancelAsync(
        [FromRoute] Guid id,
        [FromBody] CancelRideRequest request,
        CancellationToken cancellationToken)
    {
        var actorAccountId = User.GetRequiredAccountId();

        var result = await _cancelRideHandler.ExecuteAsync(
            new CancelRideCommand(id, request.Reason, actorAccountId),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/payment")]
    [Authorize]
    [ProducesResponseType<RegisterRidePaymentResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RegisterRidePaymentResult>> RegisterPaymentAsync(
        [FromRoute] Guid id,
        [FromBody] RegisterPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var actorAccountId = User.GetRequiredAccountId();

        var result = await _registerRidePaymentHandler.ExecuteAsync(
            new RegisterRidePaymentCommand(
                id,
                request.Method,
                request.AmountCents,
                request.Notes,
                request.EvidenceUrls,
                actorAccountId),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/payment/confirm")]
    [Authorize]
    [ProducesResponseType<ConfirmRidePaymentResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ConfirmRidePaymentResult>> ConfirmPaymentAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var actorAccountId = User.GetRequiredAccountId();

        var result = await _confirmRidePaymentHandler.ExecuteAsync(
            new ConfirmRidePaymentCommand(id, actorAccountId),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}/payment")]
    [Authorize]
    [ProducesResponseType<GetRidePaymentResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GetRidePaymentResult>> GetPaymentAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var actorAccountId = User.GetRequiredAccountId();
        var result = await _getRidePaymentHandler.ExecuteAsync(
            new GetRidePaymentQuery(id, actorAccountId),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/rating")]
    [Authorize]
    [ProducesResponseType<CreateRatingResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CreateRatingResult>> CreateRatingAsync(
        [FromRoute] Guid id,
        [FromBody] CreateRatingRequest request,
        CancellationToken cancellationToken)
    {
        var fromAccountId = User.GetRequiredAccountId();

        var result = await _createRatingHandler.ExecuteAsync(
            new CreateRatingCommand(id, fromAccountId, request.ToAccountId, request.Score, request.Comment),
            cancellationToken);

        return Ok(result);
    }
}
