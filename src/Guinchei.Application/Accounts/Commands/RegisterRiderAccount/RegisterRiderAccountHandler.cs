using FluentValidation;
using Guinchei.Application.Accounts.Services;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Identity;

namespace Guinchei.Application.Accounts.Commands.RegisterRiderAccount;

public sealed class RegisterRiderAccountHandler
{
    private readonly IAccountProvisioningService _accountProvisioningService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IRiderRepository _riderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegisterRiderAccountCommand> _validator;

    public RegisterRiderAccountHandler(
        IAccountProvisioningService accountProvisioningService,
        IDateTimeProvider dateTimeProvider,
        IRiderRepository riderRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegisterRiderAccountCommand> validator)
    {
        _accountProvisioningService = accountProvisioningService;
        _dateTimeProvider = dateTimeProvider;
        _riderRepository = riderRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<RegisterRiderAccountResult> ExecuteAsync(RegisterRiderAccountCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var account = await _accountProvisioningService.CreateAccountWithRoleAsync(
            command.FullName,
            command.Phone,
            command.Email,
            RoleNames.Rider,
            cancellationToken);

        var rider = await _riderRepository.EnsureCreatedAsync(account.Id, cancellationToken);
        if (command.DefaultRegionId.HasValue)
        {
            rider.SetDefaultRegion(command.DefaultRegionId.Value, _dateTimeProvider.UtcNow);
            await _riderRepository.UpdateAsync(rider, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterRiderAccountResult(
            account.Id,
            account.FullName,
            account.Phone,
            account.Email,
            account.CreatedAt);
    }
}
