using FluentValidation;

namespace Guinchei.Application.Identity.Commands.IssueToken;

public sealed class IssueTokenCommandValidator : AbstractValidator<IssueTokenCommand>
{
    public IssueTokenCommandValidator()
    {
        RuleFor(command => command.Phone)
            .NotEmpty()
            .MaximumLength(32);

        RuleFor(command => command.RequestedRole)
            .MaximumLength(32)
            .When(command => !string.IsNullOrWhiteSpace(command.RequestedRole));
    }
}
