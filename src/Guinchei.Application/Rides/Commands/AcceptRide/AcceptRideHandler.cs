using FluentValidation;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Drivers;
using Microsoft.Extensions.Logging;

namespace Guinchei.Application.Rides.Commands.AcceptRide;

public sealed class AcceptRideHandler
{
    private readonly IEventPublisher _eventPublisher;
    private readonly IDriverRepository _driverRepository;
    private readonly ILogger<AcceptRideHandler> _logger;
    private readonly IRideMetrics _rideMetrics;
    private readonly IRideRepository _rideRepository;
    private readonly IValidator<AcceptRideCommand> _validator;

    public AcceptRideHandler(
        IEventPublisher eventPublisher,
        IDriverRepository driverRepository,
        ILogger<AcceptRideHandler> logger,
        IRideMetrics rideMetrics,
        IRideRepository rideRepository,
        IValidator<AcceptRideCommand> validator)
    {
        _eventPublisher = eventPublisher;
        _driverRepository = driverRepository;
        _logger = logger;
        _rideMetrics = rideMetrics;
        _rideRepository = rideRepository;
        _validator = validator;
    }

    public async Task<AcceptRideResult> ExecuteAsync(AcceptRideCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        using var scope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["RideId"] = command.RideId,
            ["DriverAccountId"] = command.DriverAccountId
        });

        var driver = await _driverRepository.GetByAccountIdAsync(command.DriverAccountId, cancellationToken)
                     ?? throw new NotFoundException($"Driver '{command.DriverAccountId}' was not found.");

        if (driver.ApprovalStatus != DriverApprovalStatus.Approved)
        {
            throw new ForbiddenException("Only approved drivers can accept rides.");
        }

        if (!driver.IsOnline)
        {
            throw new ConflictException("Driver must be online to accept rides.");
        }

        var accepted = await _rideRepository.TryAcceptRideAsync(command.RideId, command.DriverAccountId, cancellationToken);
        if (!accepted)
        {
            throw new ConflictException("Ride is already accepted or cannot be accepted in its current status.");
        }

        var ride = await _rideRepository.GetByIdAsync(command.RideId, cancellationToken)
                   ?? throw new NotFoundException($"Ride '{command.RideId}' was not found after acceptance.");

        var acceptedAt = ride.AcceptedAt ?? DateTimeOffset.UtcNow;

        await _eventPublisher.PublishAsync(
            new RideAcceptedIntegrationEvent(
                ride.Id,
                ride.RiderAccountId,
                command.DriverAccountId,
                ride.Status,
                acceptedAt,
                acceptedAt),
            cancellationToken);

        _rideMetrics.IncrementRideAccepted(command.RideId, command.DriverAccountId);
        _logger.LogInformation(
            "AUDIT {AuditEvent} RideId {RideId} DriverAccountId {DriverAccountId} RiderAccountId {RiderAccountId} Status {RideStatus}",
            "ride_accepted",
            ride.Id,
            command.DriverAccountId,
            ride.RiderAccountId,
            ride.Status);

        return new AcceptRideResult(command.RideId, command.DriverAccountId, true);
    }
}
