using FluentValidation;

namespace Guinchei.Application.Accounts.Commands.UpdateDriverApproval;

public sealed class UpdateDriverApprovalCommandValidator : AbstractValidator<UpdateDriverApprovalCommand>
{
    public UpdateDriverApprovalCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.UpdatedByAccountId).NotEmpty();
    }
}
