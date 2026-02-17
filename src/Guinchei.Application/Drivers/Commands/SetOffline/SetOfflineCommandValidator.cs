using FluentValidation;

namespace Guinchei.Application.Drivers.Commands.SetOffline;

public sealed class SetOfflineCommandValidator : AbstractValidator<SetOfflineCommand>
{
    public SetOfflineCommandValidator()
    {
        RuleFor(command => command.DriverAccountId).NotEmpty();
    }
}

