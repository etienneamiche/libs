namespace MarbleStudio.Hosting.Results;

/// <summary>The result of a service that returns no value: success, or an expected case.</summary>
public sealed class ServiceResult
{
    private static readonly ServiceResult SuccessResult = new(null);

    private ServiceResult(ServiceError? error) => Error = error;

    /// <summary>The expected case, or <c>null</c> on success.</summary>
    public ServiceError? Error { get; }

    /// <summary>True when the service succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>A success without a value.</summary>
    public static ServiceResult Success() => SuccessResult;

    /// <summary>
    /// A success with a value. Needed when the value is typed as an interface (such as
    /// <see cref="IReadOnlyList{T}"/>), which C# never converts implicitly.
    /// </summary>
    public static ServiceResult<T> Success<T>(T value) => new(value);

    /// <summary>An expected case.</summary>
    public static ServiceResult Failure(ServiceError error) => new(error);

    /// <summary>Lets a service return its expected case directly.</summary>
    public static implicit operator ServiceResult(ServiceError error) => Failure(error);

    /// <summary>Calls the function that matches the result.</summary>
    public TResult Match<TResult>(Func<TResult> onSuccess, Func<ServiceError, TResult> onFailure) =>
        Error is null ? onSuccess() : onFailure(Error);
}
