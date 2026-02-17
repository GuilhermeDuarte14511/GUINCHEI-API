using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Guinchei.Application.Rides.Commands.DeclineRide;

public sealed class DeclineRideHandler
{
    private readonly ILogger<DeclineRideHandler> _logger;
    private readonly IRideRepository _rideRepository;
    private readonly IValidator<DeclineRideCommand> _validator;

    public DeclineRideHandler(
        ILogger<DeclineRideHandler> logger,
        IRideRepository rideRepository,
        IValidator<DeclineRideCommand> validator)
    {
        _logger = logger;
        _rideRepository = rideRepository;
        _validator = validator;
    }

    public async Task<DeclineRideResult> ExecuteAsync(DeclineRideCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        using var scope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["RideId"] = command.RideId,
            ["DriverAccountId"] = command.DriverAccountId
        });

        var reason = string.IsNullOrWhiteSpace(command.Reason)
            ? "Ride declined by driver"
            : command.Reason.Trim();

        var declined = await _rideRepository.TryDeclineRideAsync(command.RideId, command.DriverAccountId, reason, cancellationToken);
        if (!declined)
        {
            throw new ConflictException("Ride cannot be declined in its current dispatch state.");
        }

        _logger.LogInformation("Ride declined by driver.");

        return new DeclineRideResult(command.RideId, command.DriverAccountId, true);
    }
}
