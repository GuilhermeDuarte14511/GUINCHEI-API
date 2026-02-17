using FluentValidation;

namespace Guinchei.Application.Accounts.Commands.RegisterAdminAccount;

public sealed class RegisterAdminAccountCommandValidator : AbstractValidator<RegisterAdminAccountCommand>
{
    public RegisterAdminAccountCommandValidator()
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
