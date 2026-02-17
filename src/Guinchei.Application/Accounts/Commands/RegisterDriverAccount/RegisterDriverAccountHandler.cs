using FluentValidation;
using Guinchei.Application.Accounts.Services;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Identity;
using NetTopologySuite.Geometries;

namespace Guinchei.Application.Accounts.Commands.RegisterDriverAccount;

public sealed class RegisterDriverAccountHandler
{
    private readonly IAccountProvisioningService _accountProvisioningService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IDriverRepository _driverRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegisterDriverAccountCommand> _validator;

    public RegisterDriverAccountHandler(
        IAccountProvisioningService accountProvisioningService,
        IDateTimeProvider dateTimeProvider,
        IDriverRepository driverRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegisterDriverAccountCommand> validator)
    {
        _accountProvisioningService = accountProvisioningService;
        _dateTimeProvider = dateTimeProvider;
        _driverRepository = driverRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<RegisterDriverAccountResult> ExecuteAsync(RegisterDriverAccountCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var account = await _accountProvisioningService.CreateAccountWithRoleAsync(
            command.FullName,
            command.Phone,
            command.Email,
            RoleNames.Driver,
            cancellationToken);

        var driver = await _driverRepository.EnsureCreatedAsync(account.Id, command.ServiceRadiusKm, cancellationToken);

        if (command.VehicleTowServiceTypeId.HasValue)
        {
            var vehicle = new DriverVehicle(
                Guid.NewGuid(),
                account.Id,
                command.VehicleTowServiceTypeId.Value,
                command.VehiclePlate!,
                command.VehicleModel!,
                command.VehicleIsPrimary,
                _dateTimeProvider.UtcNow);

            await _driverRepository.AddVehicleAsync(vehicle, cancellationToken);
        }

        if (command.InitialLatitude.HasValue && command.InitialLongitude.HasValue)
        {
            var point = new Point(command.InitialLongitude.Value, command.InitialLatitude.Value)
            {
                SRID = 4326
            };

            await _driverRepository.UpsertLocationAsync(account.Id, point, _dateTimeProvider.UtcNow, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterDriverAccountResult(
            account.Id,
            account.FullName,
            account.Phone,
            account.Email,
            driver.ApprovalStatus,
            account.CreatedAt);
    }
}
