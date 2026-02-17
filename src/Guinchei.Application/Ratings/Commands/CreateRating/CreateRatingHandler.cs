using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Ratings.Commands.CreateRating;

public sealed class CreateRatingHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IDriverRepository _driverRepository;
    private readonly IRideRepository _rideRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateRatingCommand> _validator;

    public CreateRatingHandler(
        IDateTimeProvider dateTimeProvider,
        IDriverRepository driverRepository,
        IRideRepository rideRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateRatingCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _driverRepository = driverRepository;
        _rideRepository = rideRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CreateRatingResult> ExecuteAsync(CreateRatingCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        if (command.FromAccountId == command.ToAccountId)
        {
            throw new ConflictException("Accounts cannot rate themselves.");
        }

        var ride = await _rideRepository.GetByIdAsync(command.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{command.RideId}' was not found.");
        }

        if (ride.Status != RideStatus.Finished)
        {
            throw new ConflictException("Ratings are only allowed after a ride is finished.");
        }

        var hasRating = await _rideRepository.HasRatingFromAccountAsync(command.RideId, command.FromAccountId, cancellationToken);
        if (hasRating)
        {
            throw new ConflictException("This account has already submitted a rating for this ride.");
        }

        var isParticipant = command.FromAccountId == ride.RiderAccountId || command.FromAccountId == ride.DriverAccountId;
        if (!isParticipant)
        {
            throw new ForbiddenException("Only ride participants can rate this ride.");
        }

        var validTarget = command.ToAccountId == ride.RiderAccountId || command.ToAccountId == ride.DriverAccountId;
        if (!validTarget)
        {
            throw new ForbiddenException("Rating target must be a participant of the ride.");
        }

        var rating = new Rating(
            Guid.NewGuid(),
            ride.Id,
            command.FromAccountId,
            command.ToAccountId,
            command.Score,
            command.Comment,
            _dateTimeProvider.UtcNow);

        await _rideRepository.AddRatingAsync(rating, cancellationToken);

        if (ride.DriverAccountId == command.ToAccountId)
        {
            await _driverRepository.RegisterRatingAsync(command.ToAccountId, command.Score, _dateTimeProvider.UtcNow, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateRatingResult(rating.Id, rating.RideId, rating.ToAccountId, rating.Score);
    }
}

