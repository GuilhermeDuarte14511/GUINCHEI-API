using FluentValidation;

namespace Guinchei.Application.Accounts.Commands.RegisterDriverAccount;

public sealed class RegisterDriverAccountCommandValidator : AbstractValidator<RegisterDriverAccountCommand>
{
    public RegisterDriverAccountCommandValidator()
    {
        RuleFor(command => command.FullName)
            .NotEmpty()
            .MaximumLength(120);

        RuleFor(command => command.Phone)
            .NotEmpty()
            .MaximumLength(32);

        RuleFor(command => command.Email)
            .MaximumLength(120)
            .EmailAddress()
            .When(command => !string.IsNullOrWhiteSpace(command.Email));

        RuleFor(command => command.ServiceRadiusKm)
            .GreaterThan(0)
            .LessThanOrEqualTo(200);

        RuleFor(command => command.InitialLatitude)
            .InclusiveBetween(-90, 90)
            .When(command => command.InitialLatitude.HasValue);

        RuleFor(command => command.InitialLongitude)
            .InclusiveBetween(-180, 180)
            .When(command => command.InitialLongitude.HasValue);

        RuleFor(command => command)
            .Must(command => command.InitialLatitude.HasValue == command.InitialLongitude.HasValue)
            .WithMessage("Initial latitude and longitude must be provided together.");

        RuleFor(command => command.VehicleTowServiceTypeId)
            .NotNull()
            .When(HasAnyVehicleData)
            .WithMessage("Vehicle tow service type is required when vehicle data is provided.");

        RuleFor(command => command.VehicleTowServiceTypeId)
            .Must(value => value.HasValue && value.Value != Guid.Empty)
            .When(command => command.VehicleTowServiceTypeId.HasValue)
            .WithMessage("Vehicle tow service type is invalid.");

        RuleFor(command => command.VehiclePlate)
            .NotEmpty()
            .MaximumLength(16)
            .When(HasAnyVehicleData)
            .WithMessage("Vehicle plate is required when vehicle data is provided.");

        RuleFor(command => command.VehicleModel)
            .NotEmpty()
            .MaximumLength(100)
            .When(HasAnyVehicleData)
            .WithMessage("Vehicle model is required when vehicle data is provided.");
    }

    private static bool HasAnyVehicleData(RegisterDriverAccountCommand command)
    {
        return command.VehicleTowServiceTypeId.HasValue
               || !string.IsNullOrWhiteSpace(command.VehiclePlate)
               || !string.IsNullOrWhiteSpace(command.VehicleModel);
    }
}
