using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Payments.Models;

namespace Guinchei.Application.Payments.Queries.GetRidePayment;

public sealed class GetRidePaymentHandler
{
    private readonly IRideRepository _rideRepository;
    private readonly IValidator<GetRidePaymentQuery> _validator;

    public GetRidePaymentHandler(
        IRideRepository rideRepository,
        IValidator<GetRidePaymentQuery> validator)
    {
        _rideRepository = rideRepository;
        _validator = validator;
    }

    public async Task<GetRidePaymentResult> ExecuteAsync(GetRidePaymentQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var ride = await _rideRepository.GetByIdAsync(query.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{query.RideId}' was not found.");
        }

        if (!ride.IsParticipant(query.RequestedByAccountId))
        {
            throw new ForbiddenException("Only ride participants can view payment information.");
        }

        var payment = await _rideRepository.GetPaymentByRideIdAsync(query.RideId, cancellationToken);
        if (payment is null)
        {
            throw new NotFoundException("Ride payment was not found.");
        }

        return new GetRidePaymentResult(ride.Id, RidePaymentDetails.FromEntities(ride, payment));
    }
}
