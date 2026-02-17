using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Drivers;

namespace Guinchei.Application.Drivers.Commands.SetOnline;

public sealed class SetOnlineHandler
{
    private readonly IDriverRepository _driverRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<SetOnlineCommand> _validator;

    public SetOnlineHandler(
        IDriverRepository driverRepository,
        IUnitOfWork unitOfWork,
        IValidator<SetOnlineCommand> validator)
    {
        _driverRepository = driverRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task ExecuteAsync(SetOnlineCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var driver = await _driverRepository.GetByAccountIdAsync(command.DriverAccountId, cancellationToken);
        if (driver is null)
        {
            throw new NotFoundException($"Driver '{command.DriverAccountId}' was not found.");
        }

        if (driver.ApprovalStatus != DriverApprovalStatus.Approved)
        {
            throw new ForbiddenException("Only approved drivers can go online.");
        }

        await _driverRepository.SetOnlineAsync(command.DriverAccountId, true, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
