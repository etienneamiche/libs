namespace MarbleStudio.Hosting.Results;

/// <summary>An expected case, turned into Problem Details by the endpoint (<see cref="ServiceResultExtensions.ToProblem"/>).</summary>
/// <param name="Kind">The case, which gives the HTTP status code.</param>
/// <param name="Title">Short message, readable by the user.</param>
/// <param name="Detail">Optional detail, readable by the user.</param>
public sealed record ServiceError(ServiceErrorKind Kind, string Title, string? Detail = null)
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> NoErrors =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>Errors per field, for <see cref="ServiceErrorKind.Invalid"/>.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Errors { get; init; } = NoErrors;

    /// <summary>The resource does not exist (404).</summary>
    public static ServiceError NotFound(string title, string? detail = null) => new(ServiceErrorKind.NotFound, title, detail);

    /// <summary>The request conflicts with the current state (409).</summary>
    public static ServiceError Conflict(string title, string? detail = null) => new(ServiceErrorKind.Conflict, title, detail);

    /// <summary>The current user may not do this (403).</summary>
    public static ServiceError Forbidden(string title, string? detail = null) => new(ServiceErrorKind.Forbidden, title, detail);

    /// <summary>A business rule is not met (422).</summary>
    public static ServiceError Rule(string title, string? detail = null) => new(ServiceErrorKind.Rule, title, detail);

    /// <summary>The input is invalid, with errors per field (400).</summary>
    public static ServiceError Invalid(string title, IReadOnlyDictionary<string, IReadOnlyList<string>> errors) =>
        new(ServiceErrorKind.Invalid, title) { Errors = errors };
}
