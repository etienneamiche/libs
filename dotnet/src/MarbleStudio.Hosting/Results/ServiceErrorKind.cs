namespace MarbleStudio.Hosting.Results;

/// <summary>Les cas prévus qu'un service renvoie au lieu de lever une exception.</summary>
public enum ServiceErrorKind
{
    /// <summary>Introuvable (404).</summary>
    NotFound,

    /// <summary>Conflit avec l'état actuel, par exemple un doublon (409).</summary>
    Conflict,

    /// <summary>Action interdite à l'utilisateur courant (403).</summary>
    Forbidden,

    /// <summary>Entrée invalide, avec le détail par champ (400).</summary>
    Invalid,

    /// <summary>Règle métier non respectée (422).</summary>
    Rule,
}
