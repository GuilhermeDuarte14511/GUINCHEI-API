using FluentValidation;

namespace Guinchei.Application.Accounts.Commands.RegisterRiderAccount;

public sealed class RegisterRiderAccountCommandValidator : AbstractValidator<RegisterRiderAccountCommand>
{
    public RegisterRiderAccountCommandValidator()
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
    }
}
