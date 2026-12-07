using System.Diagnostics.CodeAnalysis;

namespace MarbleStudio.Hosting.Results;

/// <summary>
/// The result of a service that returns a value: the value, or an expected case. The service returns either one
/// directly (<c>return invoice;</c>, <c>return ServiceError.NotFound("…");</c>), or uses
/// <see cref="ServiceResult.Success{T}(T)"/> when the value is typed as an interface.
/// </summary>
public sealed class ServiceResult<T>
{
    private readonly T? value;

    internal ServiceResult(T value) => this.value = value;

    private ServiceResult(ServiceError error) => Error = error;

    /// <summary>The expected case, or <c>null</c> on success.</summary>
    public ServiceError? Error { get; }

    /// <summary>True when the service succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>The value. Throws when the result is a failure: check <see cref="IsSuccess"/> first.</summary>
    public T Value => IsSuccess ? value! : throw new InvalidOperationException($"The result is a failure ({Error!.Kind}): it has no value.");

    /// <summary>Lets a service return its value directly.</summary>
    [SuppressMessage("Design", "CA1000", Justification = "The implicit conversion is the intended use: a service returns its value.")]
    public static implicit operator ServiceResult<T>(T value) => new(value);

    /// <summary>Lets a service return its expected case directly.</summary>
    [SuppressMessage("Design", "CA1000", Justification = "The implicit conversion is the intended use: a service returns its expected case.")]
    public static implicit operator ServiceResult<T>(ServiceError error) => new(error);

    /// <summary>Calls the function that matches the result.</summary>
    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<ServiceError, TResult> onFailure) =>
        Error is null ? onSuccess(value!) : onFailure(Error);
}
