using FluentValidation;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Admin.Rides.Queries.ListActiveRides;

public sealed class ListActiveRidesHandler
{
    private readonly IRideRepository _rideRepository;
    private readonly IValidator<ListActiveRidesQuery> _validator;

    public ListActiveRidesHandler(
        IRideRepository rideRepository,
        IValidator<ListActiveRidesQuery> validator)
    {
        _rideRepository = rideRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<ActiveRideDto>> ExecuteAsync(ListActiveRidesQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var rides = await _rideRepository.ListActiveRidesAsync(query.Limit, cancellationToken);
        return rides.Select(ActiveRideDto.FromEntity).ToArray();
    }
}
