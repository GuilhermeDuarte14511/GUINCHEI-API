using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Guinchei.Application.Accounts.Commands.UpdateDriverApproval;

public sealed class UpdateDriverApprovalHandler
{
    private readonly IDriverRepository _driverRepository;
    private readonly ILogger<UpdateDriverApprovalHandler> _logger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdateDriverApprovalCommand> _validator;

    public UpdateDriverApprovalHandler(
        IDriverRepository driverRepository,
        ILogger<UpdateDriverApprovalHandler> logger,
        IUnitOfWork unitOfWork,
        IValidator<UpdateDriverApprovalCommand> validator)
    {
        _driverRepository = driverRepository;
        _logger = logger;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<UpdateDriverApprovalResult> ExecuteAsync(UpdateDriverApprovalCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var driver = await _driverRepository.GetByAccountIdAsync(command.AccountId, cancellationToken);
        if (driver is null)
        {
            throw new NotFoundException($"Driver '{command.AccountId}' was not found.");
        }

        var previousStatus = driver.ApprovalStatus;

        await _driverRepository.UpdateApprovalStatusAsync(command.AccountId, command.ApprovalStatus, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "AUDIT {AuditEvent} DriverAccountId {DriverAccountId} PreviousStatus {PreviousStatus} NewStatus {NewStatus} UpdatedByAccountId {UpdatedByAccountId}",
            "driver_approval_updated",
            command.AccountId,
            previousStatus,
            command.ApprovalStatus,
            command.UpdatedByAccountId);

        return new UpdateDriverApprovalResult(command.AccountId, command.ApprovalStatus);
    }
}
