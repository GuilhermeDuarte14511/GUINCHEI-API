using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Rides.Queries.GetRideById;

public sealed class GetRideByIdHandler
{
    private readonly IRideRepository _rideRepository;
    private readonly IValidator<GetRideByIdQuery> _validator;

    public GetRideByIdHandler(IRideRepository rideRepository, IValidator<GetRideByIdQuery> validator)
    {
        _rideRepository = rideRepository;
        _validator = validator;
    }

    public async Task<RideDetailsDto> ExecuteAsync(GetRideByIdQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var ride = await _rideRepository.GetByIdAsync(query.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{query.RideId}' was not found.");
        }

        return new RideDetailsDto(
            ride.Id,
            ride.RiderAccountId,
            ride.DriverAccountId,
            ride.Status,
            ride.EstimatedDistanceKm,
            ride.EstimatedDurationMinutes,
            ride.EstimatedPriceCents,
            ride.PricingVersion,
            ride.FinalPriceCents,
            ride.CreatedAt,
            ride.UpdatedAt,
            ride.AcceptedAt,
            ride.FinishedAt,
            ride.CancellationReason,
            ride.PricingBreakdownJson);
    }
}

