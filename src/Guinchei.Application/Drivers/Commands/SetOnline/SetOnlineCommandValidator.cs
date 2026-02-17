using FluentValidation;

namespace Guinchei.Application.Drivers.Commands.SetOnline;

public sealed class SetOnlineCommandValidator : AbstractValidator<SetOnlineCommand>
{
    public SetOnlineCommandValidator()
    {
        RuleFor(command => command.DriverAccountId).NotEmpty();
    }
}

