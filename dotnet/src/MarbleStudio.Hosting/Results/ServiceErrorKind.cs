namespace MarbleStudio.Hosting.Results;

/// <summary>The expected cases a service returns instead of throwing an exception.</summary>
public enum ServiceErrorKind
{
    /// <summary>Not found (404).</summary>
    NotFound,

    /// <summary>Conflict with the current state, such as a duplicate (409).</summary>
    Conflict,

    /// <summary>Action forbidden to the current user (403).</summary>
    Forbidden,

    /// <summary>Invalid input, with errors per field (400).</summary>
    Invalid,

    /// <summary>Business rule not met (422).</summary>
    Rule,
}
