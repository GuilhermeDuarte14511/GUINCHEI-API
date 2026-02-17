using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Payments.Models;
using Guinchei.Domain.Payments;

namespace Guinchei.Application.Payments.Commands.ConfirmRidePayment;

public sealed class ConfirmRidePaymentHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IRideRepository _rideRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ConfirmRidePaymentCommand> _validator;

    public ConfirmRidePaymentHandler(
        IDateTimeProvider dateTimeProvider,
        IRideRepository rideRepository,
        IUnitOfWork unitOfWork,
        IValidator<ConfirmRidePaymentCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _rideRepository = rideRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ConfirmRidePaymentResult> ExecuteAsync(ConfirmRidePaymentCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var ride = await _rideRepository.GetByIdAsync(command.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{command.RideId}' was not found.");
        }

        var payment = await _rideRepository.GetPaymentByRideIdAsync(command.RideId, cancellationToken);
        if (payment is null)
        {
            throw new NotFoundException("Ride payment was not found.");
        }

        if (!ride.IsParticipant(command.ConfirmedByAccountId))
        {
            throw new ForbiddenException("Only ride participants can view payment information.");
        }

        if (command.ConfirmedByAccountId != ride.RiderAccountId)
        {
            throw new ForbiddenException("Only the rider can confirm payment.");
        }

        if (payment.Status == PaymentStatus.Confirmed)
        {
            return new ConfirmRidePaymentResult(ride.Id, RidePaymentDetails.FromEntities(ride, payment));
        }

        var now = _dateTimeProvider.UtcNow;
        ride.ConfirmPayment(payment, command.ConfirmedByAccountId, now);

        await _rideRepository.UpdatePaymentAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ConfirmRidePaymentResult(ride.Id, RidePaymentDetails.FromEntities(ride, payment));
    }
}
