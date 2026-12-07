# MarbleStudio.Hosting

Le socle des backends .NET 11 de l'écosystème `services`. Deux lignes dans `Program.cs` :

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.AddMarbleStudioDefaults();

var app = builder.Build();
app.UseMarbleStudioDefaults();
app.Run();
```

## Ce qui est branché

| Brique | Comportement |
|---|---|
| Logs | JSON sur la sortie standard, horodatage UTC, `TraceId` et `SpanId` dans chaque entrée |
| OpenTelemetry | Traces et métriques ASP.NET Core et `HttpClient`, sondes exclues des traces. **Export désactivé par défaut** : il s'active quand `OTEL_EXPORTER_OTLP_ENDPOINT` est définie |
| Erreurs | Problem Details (RFC 9457) pour les exceptions et les codes d'erreur sans corps, avec le `traceId`, jamais le détail de l'exception |
| Corrélation | En-tête de réponse `X-Trace-Id` sur chaque réponse, erreurs 500 comprises : l'identifiant de trace W3C de la requête (32 caractères hexadécimaux), le même que le `traceId` des Problem Details |
| Validation | Les validateurs FluentValidation de l'assembly de l'app sont enregistrés et appliqués à chaque argument d'action, selon le type déclaré du paramètre : une entrée invalide donne un 400 `ValidationProblemDetails`, détail par champ |
| Sondes | `/healthz` (le processus répond, sans vérifier les dépendances) et `/ready` (tous les *health checks* de l'app), anonymes |
| OpenAPI | `/openapi/v1.json` et Scalar (`/scalar/`), seulement dans les environnements `Local` et `Development` |
| Contrôleurs | `AddControllers`, énumérations sérialisées en chaînes, et décrites par leurs noms dans OpenAPI |

Options : `builder.AddMarbleStudioDefaults(options => …)`.

- `ServiceName` : le nom du service dans la télémétrie (par défaut, le nom de l'application).
- `ValidatorAssemblies` : les assemblies où chercher les validateurs (par défaut, celle de l'application).

Limites de la validation : les clés d'erreur sont les noms de propriétés du validateur, sans le nom du paramètre (deux arguments validés partagent donc les mêmes clés, un message identique n'apparaissant qu'une fois), et une collection n'est pas validée élément par élément : un validateur de la collection s'en charge (`RuleForEach`).

## `ServiceResult`

Un cas prévu (introuvable, conflit, interdit, invalide, règle métier) n'est pas une exception : le service renvoie un `ServiceResult<T>` (ou `ServiceResult` sans valeur), que le contrôleur traduit en réponse.

```csharp
public async Task<ServiceResult<InvoiceResponse>> GetAsync(int id, CancellationToken cancellationToken)
{
    var invoice = await dal.FindAsync(id, cancellationToken);
    return invoice is null ? ServiceError.NotFound("Facture introuvable") : invoice;
}

[HttpGet("{id:int}")]
public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
    (await invoices.GetAsync(id, cancellationToken)).ToActionResult(this, Ok);
```

Quand la valeur est typée par une interface (`IReadOnlyList<T>`…), C# ne la convertit pas implicitement : `return ServiceResult.Success(items);`. Un service sans valeur renvoie `ServiceResult.Success()`.

| `ServiceErrorKind` | Statut |
|---|---|
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Forbidden` | 403 |
| `Invalid` | 400, avec le détail par champ (`ServiceError.Invalid(title, errors)`) |
| `Rule` | 422 |

L'authentification et `ICurrentUser` arrivent avec l'étape OpenAPI et auth de la phase 6.
