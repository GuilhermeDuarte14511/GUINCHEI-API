using FluentValidation;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Rides.Commands.UpdateRideStatus;

public sealed class UpdateRideStatusHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IEventPublisher _eventPublisher;
    private readonly IRideRepository _rideRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdateRideStatusCommand> _validator;

    public UpdateRideStatusHandler(
        IDateTimeProvider dateTimeProvider,
        IEventPublisher eventPublisher,
        IRideRepository rideRepository,
        IUnitOfWork unitOfWork,
        IValidator<UpdateRideStatusCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _eventPublisher = eventPublisher;
        _rideRepository = rideRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<UpdateRideStatusResult> ExecuteAsync(UpdateRideStatusCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        if (command.TargetStatus == RideStatus.Accepted)
        {
            throw new ConflictException("Use the accept endpoint to mark a ride as accepted.");
        }

        if (command.TargetStatus is RideStatus.Canceled or RideStatus.Expired)
        {
            throw new ConflictException("Use the dedicated cancel/dispatch endpoints for canceled or expired transitions.");
        }

        var ride = await _rideRepository.GetByIdAsync(command.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{command.RideId}' was not found.");
        }

        if (!command.ActorAccountId.HasValue || command.ActorAccountId.Value == Guid.Empty)
        {
            throw new ForbiddenException("Driver account id is required.");
        }

        if (!ride.DriverAccountId.HasValue || ride.DriverAccountId.Value != command.ActorAccountId.Value)
        {
            throw new ForbiddenException("Only the assigned driver can update ride status.");
        }

        var now = _dateTimeProvider.UtcNow;
        ride.TransitionTo(command.TargetStatus, now, command.ActorAccountId, command.Reason, command.FinalPriceCents);

        await _rideRepository.AddStatusHistoryAsync(
            new RideStatusHistory(Guid.NewGuid(), ride.Id, ride.Status, command.Reason, command.ActorAccountId, now),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new RideStatusChangedIntegrationEvent(
                ride.Id,
                ride.RiderAccountId,
                ride.DriverAccountId,
                ride.Status,
                command.Reason,
                ride.FinalPriceCents,
                now),
            cancellationToken);

        return new UpdateRideStatusResult(ride.Id, ride.Status);
    }
}
