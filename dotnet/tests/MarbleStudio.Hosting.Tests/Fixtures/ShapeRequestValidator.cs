using FluentValidation;

namespace MarbleStudio.Hosting.Tests.Fixtures;

/// <summary>Validates the declared type only: a derived instance must still go through it.</summary>
internal sealed class ShapeRequestValidator : AbstractValidator<ShapeRequest>
{
    public ShapeRequestValidator() => RuleFor(shape => shape.Name).NotEmpty();
}
