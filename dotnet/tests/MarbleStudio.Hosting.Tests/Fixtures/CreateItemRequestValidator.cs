using FluentValidation;

namespace MarbleStudio.Hosting.Tests.Fixtures;

internal sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty();
        RuleFor(request => request.Quantity).GreaterThan(0);
    }
}
