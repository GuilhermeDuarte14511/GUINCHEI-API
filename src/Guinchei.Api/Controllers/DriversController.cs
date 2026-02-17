using Guinchei.Api.Authorization;
using Guinchei.Api.Contracts.Drivers;
using Guinchei.Api.Extensions;
using Guinchei.Application.Drivers.Commands.SetOffline;
using Guinchei.Application.Drivers.Commands.SetOnline;
using Guinchei.Application.Drivers.Commands.UpdateLocation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Guinchei.Api.Controllers;

[ApiController]
[Route("api/drivers")]
[Authorize(Policy = PolicyNames.DriverOnly)]
public sealed class DriversController : ControllerBase
{
    private readonly SetOfflineHandler _setOfflineHandler;
    private readonly SetOnlineHandler _setOnlineHandler;
    private readonly UpdateLocationHandler _updateLocationHandler;

    public DriversController(
        SetOfflineHandler setOfflineHandler,
        SetOnlineHandler setOnlineHandler,
        UpdateLocationHandler updateLocationHandler)
    {
        _setOfflineHandler = setOfflineHandler;
        _setOnlineHandler = setOnlineHandler;
        _updateLocationHandler = updateLocationHandler;
    }

    [HttpPost("online")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetOnlineAsync(CancellationToken cancellationToken)
    {
        var driverAccountId = User.GetRequiredAccountId();
        await _setOnlineHandler.ExecuteAsync(new SetOnlineCommand(driverAccountId), cancellationToken);
        return NoContent();
    }

    [HttpPost("offline")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetOfflineAsync(CancellationToken cancellationToken)
    {
        var driverAccountId = User.GetRequiredAccountId();
        await _setOfflineHandler.ExecuteAsync(new SetOfflineCommand(driverAccountId), cancellationToken);
        return NoContent();
    }

    [HttpPost("location")]
    [EnableRateLimiting("driver-location")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateLocationAsync([FromBody] UpdateLocationRequest request, CancellationToken cancellationToken)
    {
        var driverAccountId = User.GetRequiredAccountId();

        await _updateLocationHandler.ExecuteAsync(
            new UpdateLocationCommand(driverAccountId, request.Latitude, request.Longitude),
            cancellationToken);

        return NoContent();
    }
}
