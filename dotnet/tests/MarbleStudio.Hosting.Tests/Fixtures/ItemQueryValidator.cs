using FluentValidation;

namespace MarbleStudio.Hosting.Tests.Fixtures;

internal sealed class ItemQueryValidator : AbstractValidator<ItemQuery>
{
    public ItemQueryValidator() => RuleFor(query => query.Quantity).GreaterThan(0);
}
