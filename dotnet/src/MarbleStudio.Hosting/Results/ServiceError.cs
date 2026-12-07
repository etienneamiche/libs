namespace MarbleStudio.Hosting.Results;

/// <summary>Un cas prévu, traduit en Problem Details par le contrôleur.</summary>
/// <param name="Kind">Le cas, qui donne le code HTTP.</param>
/// <param name="Title">Message court, lisible par l'utilisateur.</param>
/// <param name="Detail">Précision facultative, lisible par l'utilisateur.</param>
public sealed record ServiceError(ServiceErrorKind Kind, string Title, string? Detail = null)
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors = new Dictionary<string, string[]>();

    /// <summary>Erreurs par champ, pour <see cref="ServiceErrorKind.Invalid"/>.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; init; } = NoErrors;

    public static ServiceError NotFound(string title, string? detail = null) => new(ServiceErrorKind.NotFound, title, detail);

    public static ServiceError Conflict(string title, string? detail = null) => new(ServiceErrorKind.Conflict, title, detail);

    public static ServiceError Forbidden(string title, string? detail = null) => new(ServiceErrorKind.Forbidden, title, detail);

    public static ServiceError Rule(string title, string? detail = null) => new(ServiceErrorKind.Rule, title, detail);

    public static ServiceError Invalid(string title, IReadOnlyDictionary<string, string[]> errors) =>
        new(ServiceErrorKind.Invalid, title) { Errors = errors };
}
