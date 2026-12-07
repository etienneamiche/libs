using MarbleStudio.Hosting.Results;
using Shouldly;

namespace MarbleStudio.Hosting.Tests;

public sealed class ServiceResultTests
{
    [Fact]
    public void Value_WhenSuccess_ReturnsIt()
    {
        ServiceResult<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Error.ShouldBeNull();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void Value_WhenFailure_Throws()
    {
        ServiceResult<int> result = ServiceError.NotFound("Introuvable");

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Kind.ShouldBe(ServiceErrorKind.NotFound);
        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Match_CallsTheBranchOfTheResult()
    {
        ServiceResult<int> success = 1;
        ServiceResult<int> failure = ServiceError.Conflict("Doublon");

        success.Match(value => $"ok {value}", error => error.Title).ShouldBe("ok 1");
        failure.Match(value => $"ok {value}", error => error.Title).ShouldBe("Doublon");
    }

    [Fact]
    public void ResultWithoutValue_HoldsSuccessOrError()
    {
        ServiceResult failure = ServiceError.Rule("Facture déjà payée");

        ServiceResult.Success().IsSuccess.ShouldBeTrue();
        failure.IsSuccess.ShouldBeFalse();
        failure.Match(() => "ok", error => error.Title).ShouldBe("Facture déjà payée");
    }

    [Fact]
    public void Success_AcceptsAValueTypedAsAnInterface()
    {
        IReadOnlyList<string> names = ["Lampe"];

        ServiceResult<IReadOnlyList<string>> result = ServiceResult.Success(names);

        result.Value.ShouldBeSameAs(names);
    }

    [Theory]
    [InlineData(ServiceErrorKind.NotFound, 404)]
    [InlineData(ServiceErrorKind.Conflict, 409)]
    [InlineData(ServiceErrorKind.Forbidden, 403)]
    [InlineData(ServiceErrorKind.Invalid, 400)]
    [InlineData(ServiceErrorKind.Rule, 422)]
    public void StatusCodeOf_MapsEachKind(ServiceErrorKind kind, int expected) =>
        ServiceResultExtensions.StatusCodeOf(kind).ShouldBe(expected);
}
