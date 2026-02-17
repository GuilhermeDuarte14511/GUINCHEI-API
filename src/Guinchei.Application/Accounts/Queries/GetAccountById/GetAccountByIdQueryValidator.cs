using FluentValidation;

namespace Guinchei.Application.Accounts.Queries.GetAccountById;

public sealed class GetAccountByIdQueryValidator : AbstractValidator<GetAccountByIdQuery>
{
    public GetAccountByIdQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
