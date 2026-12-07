namespace MarbleStudio.Hosting.Results;

/// <summary>Le résultat d'un service qui ne renvoie pas de valeur : succès, ou un cas prévu.</summary>
public sealed class ServiceResult
{
    private ServiceResult(ServiceError? error) => Error = error;

    public static ServiceResult Success { get; } = new(null);

    /// <summary>Le cas prévu, ou <c>null</c> en cas de succès.</summary>
    public ServiceError? Error { get; }

    public bool IsSuccess => Error is null;

    public static ServiceResult Failure(ServiceError error) => new(error);

    public static implicit operator ServiceResult(ServiceError error) => Failure(error);

    public TResult Match<TResult>(Func<TResult> onSuccess, Func<ServiceError, TResult> onFailure) =>
        Error is null ? onSuccess() : onFailure(Error);
}
