using System.Diagnostics.CodeAnalysis;

namespace MarbleStudio.Hosting.Results;

/// <summary>
/// Le résultat d'un service qui renvoie une valeur : la valeur, ou un cas prévu. Le service renvoie l'une ou
/// l'autre directement (<c>return invoice;</c>, <c>return ServiceError.NotFound("Facture introuvable");</c>).
/// </summary>
public sealed class ServiceResult<T>
{
    private readonly T? value;

    private ServiceResult(T value) => this.value = value;

    private ServiceResult(ServiceError error) => Error = error;

    /// <summary>Le cas prévu, ou <c>null</c> en cas de succès.</summary>
    public ServiceError? Error { get; }

    public bool IsSuccess => Error is null;

    /// <summary>La valeur. Lève une exception si le résultat est un échec : lire <see cref="IsSuccess"/> avant.</summary>
    public T Value => IsSuccess ? value! : throw new InvalidOperationException($"Le résultat est un échec ({Error!.Kind}) : il n'a pas de valeur.");

    [SuppressMessage("Design", "CA1000", Justification = "La conversion implicite est l'usage prévu : un service renvoie sa valeur.")]
    public static implicit operator ServiceResult<T>(T value) => new(value);

    [SuppressMessage("Design", "CA1000", Justification = "La conversion implicite est l'usage prévu : un service renvoie son cas prévu.")]
    public static implicit operator ServiceResult<T>(ServiceError error) => new(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<ServiceError, TResult> onFailure) =>
        Error is null ? onSuccess(value!) : onFailure(Error);
}
