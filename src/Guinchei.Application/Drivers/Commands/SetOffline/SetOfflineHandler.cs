using FluentValidation;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Drivers.Commands.SetOffline;

public sealed class SetOfflineHandler
{
    private readonly IDriverRepository _driverRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<SetOfflineCommand> _validator;

    public SetOfflineHandler(
        IDriverRepository driverRepository,
        IUnitOfWork unitOfWork,
        IValidator<SetOfflineCommand> validator)
    {
        _driverRepository = driverRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task ExecuteAsync(SetOfflineCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        await _driverRepository.SetOnlineAsync(command.DriverAccountId, false, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
