using FluentValidation;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Rides;
using Microsoft.Extensions.Logging;

namespace Guinchei.Application.Rides.Commands.CancelRide;

public sealed class CancelRideHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<CancelRideHandler> _logger;
    private readonly IRideRepository _rideRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CancelRideCommand> _validator;

    public CancelRideHandler(
        IDateTimeProvider dateTimeProvider,
        IEventPublisher eventPublisher,
        ILogger<CancelRideHandler> logger,
        IRideRepository rideRepository,
        IUnitOfWork unitOfWork,
        IValidator<CancelRideCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _eventPublisher = eventPublisher;
        _logger = logger;
        _rideRepository = rideRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CancelRideResult> ExecuteAsync(CancelRideCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        using var scope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["RideId"] = command.RideId,
            ["ActorAccountId"] = command.ByAccountId
        });

        var ride = await _rideRepository.GetByIdAsync(command.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{command.RideId}' was not found.");
        }

        var now = _dateTimeProvider.UtcNow;
        ride.Cancel(command.Reason, command.ByAccountId, now);

        await _rideRepository.AddStatusHistoryAsync(
            new RideStatusHistory(Guid.NewGuid(), ride.Id, RideStatus.Canceled, command.Reason, command.ByAccountId, now),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new RideCanceledIntegrationEvent(
                ride.Id,
                ride.RiderAccountId,
                ride.DriverAccountId,
                command.ByAccountId,
                command.Reason,
                ride.Status,
                ride.CanceledAt ?? now,
                now),
            cancellationToken);

        _logger.LogInformation(
            "AUDIT {AuditEvent} RideId {RideId} RiderAccountId {RiderAccountId} DriverAccountId {DriverAccountId} ByAccountId {ByAccountId} Reason {Reason}",
            "ride_canceled",
            ride.Id,
            ride.RiderAccountId,
            ride.DriverAccountId,
            command.ByAccountId,
            command.Reason);

        return new CancelRideResult(ride.Id, ride.Status, command.Reason);
    }
}
