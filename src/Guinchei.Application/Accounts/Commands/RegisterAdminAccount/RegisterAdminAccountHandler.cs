using FluentValidation;
using Guinchei.Application.Accounts.Services;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Identity;

namespace Guinchei.Application.Accounts.Commands.RegisterAdminAccount;

public sealed class RegisterAdminAccountHandler
{
    private readonly IAccountProvisioningService _accountProvisioningService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegisterAdminAccountCommand> _validator;

    public RegisterAdminAccountHandler(
        IAccountProvisioningService accountProvisioningService,
        IUnitOfWork unitOfWork,
        IValidator<RegisterAdminAccountCommand> validator)
    {
        _accountProvisioningService = accountProvisioningService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<RegisterAdminAccountResult> ExecuteAsync(RegisterAdminAccountCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var account = await _accountProvisioningService.CreateAccountWithRoleAsync(
            command.FullName,
            command.Phone,
            command.Email,
            RoleNames.Admin,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterAdminAccountResult(
            account.Id,
            account.FullName,
            account.Phone,
            account.Email,
            account.CreatedAt);
    }
}
