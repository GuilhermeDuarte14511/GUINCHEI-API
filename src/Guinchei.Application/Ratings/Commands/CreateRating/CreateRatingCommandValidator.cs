using FluentValidation;

namespace Guinchei.Application.Ratings.Commands.CreateRating;

public sealed class CreateRatingCommandValidator : AbstractValidator<CreateRatingCommand>
{
    public CreateRatingCommandValidator()
    {
        RuleFor(command => command.RideId).NotEmpty();
        RuleFor(command => command.FromAccountId).NotEmpty();
        RuleFor(command => command.ToAccountId).NotEmpty();
        RuleFor(command => command.Score).InclusiveBetween(1, 5);
        RuleFor(command => command.Comment).MaximumLength(300);
    }
}

