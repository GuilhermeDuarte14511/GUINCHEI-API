using FluentValidation;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Common.ValueObjects;

namespace Guinchei.Application.Drivers.Commands.UpdateLocation;

public sealed class UpdateLocationHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IDriverRepository _driverRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdateLocationCommand> _validator;

    public UpdateLocationHandler(
        IDateTimeProvider dateTimeProvider,
        IDriverRepository driverRepository,
        IUnitOfWork unitOfWork,
        IValidator<UpdateLocationCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _driverRepository = driverRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task ExecuteAsync(UpdateLocationCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var point = new GeoPoint(command.Latitude, command.Longitude).ToPoint();

        await _driverRepository.UpsertLocationAsync(
            command.DriverAccountId,
            point,
            _dateTimeProvider.UtcNow,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
