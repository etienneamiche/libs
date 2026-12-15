# MarbleStudio.Hosting

Le socle des backends .NET 11 de l'écosystème `services`, écrits en minimal APIs. Deux lignes dans `Program.cs`, plus le groupe des routes de l'app :

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.AddMarbleStudioDefaults();

var app = builder.Build();
app.UseMarbleStudioDefaults();

var api = app.MapGroup("/api").WithFluentValidation();
api.MapGet("/invoices/{id:int}", GetInvoiceEndpoint.GetAsync);

app.Run();
```

## Ce qui est branché

| Brique | Comportement |
|---|---|
| Logs | JSON sur la sortie standard, horodatage UTC, `TraceId` et `SpanId` dans chaque entrée |
| OpenTelemetry | Traces et métriques ASP.NET Core et `HttpClient`, sondes exclues des traces. **Export désactivé par défaut** : il s'active quand `OTEL_EXPORTER_OTLP_ENDPOINT` est définie |
| Erreurs | Problem Details (RFC 9457) pour les exceptions et les codes d'erreur sans corps, avec le `traceId`, jamais le détail de l'exception |
| Corrélation | En-tête de réponse `X-Trace-Id` sur chaque réponse, erreurs 500 comprises : l'identifiant de trace W3C de la requête (32 caractères hexadécimaux), le même que le `traceId` des Problem Details |
| Validation | Les validateurs FluentValidation de l'assembly de l'app sont enregistrés. `WithFluentValidation()`, posé sur un groupe de routes (ou une route), les applique à chaque argument du *handler*, selon le type déclaré du paramètre : une entrée invalide donne un 400 `HttpValidationProblemDetails`, détail par champ, annoncé dans OpenAPI. Une route hors de ce groupe n'est pas validée |
| Sondes | `/healthz` (le processus répond, sans vérifier les dépendances) et `/ready` (tous les *health checks* de l'app), anonymes |
| OpenAPI | `/openapi/v1.json` et Scalar (`/scalar/`), seulement dans les environnements `Local` et `Development` |
| JSON | Énumérations sérialisées en chaînes, et décrites par leurs noms dans OpenAPI |

Options : `builder.AddMarbleStudioDefaults(options => …)`.

- `ServiceName` : le nom du service dans la télémétrie (par défaut, le nom de l'application).
- `ValidatorAssemblies` : les assemblies où chercher les validateurs (par défaut, celle de l'application).

Limites de la validation : les clés d'erreur sont les noms de propriétés du validateur, sans le nom du paramètre (deux arguments validés partagent donc les mêmes clés, un message identique n'apparaissant qu'une fois), et une collection n'est pas validée élément par élément : un validateur de la collection s'en charge (`RuleForEach`).

## `ServiceResult`

Un cas prévu (introuvable, conflit, interdit, invalide, règle métier) n'est pas une exception : le traitement renvoie un `ServiceResult<T>` (ou `ServiceResult` sans valeur), que la route traduit en `TypedResults` par `ToResult`.

```csharp
// Features/Invoices/GetInvoice/GetInvoiceHandler.cs : le traitement
public static async Task<ServiceResult<InvoiceResponse>> HandleAsync(int id, AppDbContext db, CancellationToken cancellationToken)
{
    var invoice = await db.Invoices.FindAsync([id], cancellationToken);
    return invoice is null ? ServiceError.NotFound("Facture introuvable") : new InvoiceResponse(invoice.Id, invoice.Total);
}

// Features/Invoices/GetInvoice/GetInvoiceEndpoint.cs : la route, qui traduit le résultat
public static async Task<Results<Ok<InvoiceResponse>, ProblemHttpResult>> GetAsync(int id, AppDbContext db, CancellationToken cancellationToken) =>
    (await GetInvoiceHandler.HandleAsync(id, db, cancellationToken)).ToResult(TypedResults.Ok);
```

Sans valeur : `result.ToResult(TypedResults.NoContent)`. `ServiceError.ToProblem()` donne la réponse d'un cas prévu seul.

OpenAPI déduit le succès du type de retour (`Ok<InvoiceResponse>`), mais pas le statut d'un `ProblemHttpResult`, connu seulement à l'exécution : une route annonce ses cas prévus par `.ProducesProblem(StatusCodes.Status404NotFound)`.

Quand la valeur est typée par une interface (`IReadOnlyList<T>`…), C# ne la convertit pas implicitement : `return ServiceResult.Success(items);`. Un service sans valeur renvoie `ServiceResult.Success()`.

| `ServiceErrorKind` | Statut |
|---|---|
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Forbidden` | 403 |
| `Invalid` | 400, avec le détail par champ (`ServiceError.Invalid(title, errors)`) |
| `Rule` | 422 |

## Authentification et permissions

Une app sans `UseAuthentication` reste ouverte, comme avant. Avec lui, **chaque endpoint exige un utilisateur connecté**, sauf ceux qui déclarent `.AllowAnonymous()` : les sondes, OpenAPI et Scalar le font déjà.

```csharp
builder.AddMarbleStudioDefaults(options => options.UseAuthentication(roles => roles
    .Role("admin", Permissions.InvoicesRead, Permissions.InvoicesWrite)
    .Role("lecteur", Permissions.InvoicesRead)));

// …
var api = app.MapGroup("/api").WithFluentValidation();
api.ProducesAuthProblems();                             // 401 annoncé dans OpenAPI
api.MapCurrentUser();                                   // GET /api/me, pour le front
api.MapPost("/invoices", CreateInvoiceEndpoint.PostAsync).RequirePermission(Permissions.InvoicesWrite);
```

Le code vérifie des **permissions**, jamais des rôles. Les rôles viennent des groupes Authentik nommés `<Application>-<rôle>` (`factures-admin` donne le rôle `admin`) ; les autres groupes sont ignorés. `Application` s'écrit en minuscules, chiffres et tirets simples, comme les groupes. Le préfixe ne distingue pas `notes` de `notes-pro` : dans `notes`, le groupe `notes-pro-admin` donne le rôle `pro-admin`, sans effet tant que la table de `notes` ne déclare pas ce rôle. La table ci-dessus donne les permissions de chaque rôle, et chaque permission qu'elle nomme reçoit sa *policy* : `RequirePermission` répond 403 (Problem Details) sans elle. Une route qui exige une permission absente de la table empêche l'app de démarrer. Sans utilisateur, la réponse est un 401 (Problem Details).

OpenAPI annonce le 401 et le 403 des routes `RequirePermission`, et le 401 de `MapCurrentUser`. Pour les autres routes protégées par la règle par défaut, `ProducesAuthProblems()` sur leur groupe annonce le 401, que le client généré du front connaît alors.

`ICurrentUser`, injecté dans un *handler*, est le seul accès à l'identité : `Id`, `Name` (l'identifiant à défaut), `Email`, `Roles`, `Permissions`, `HasPermission(…)`. Sur une route anonyme, `IsAuthenticated` vaut `false` et `Id` lève une exception. `MapCurrentUser()` répond `CurrentUserResponse` : l'identifiant, le nom, l'email, les rôles et les permissions, triés.

Le mode se choisit dans la configuration, section `MarbleStudio:Auth` :

| Clé | Rôle |
|---|---|
| `Mode` | `Oidc`, `ForwardAuth` ou `Local` |
| `Application` | Préfixe des groupes Authentik de l'app |
| `Authority`, `Audience` | `Oidc` : l'émetteur Authentik (https), dont le document de découverte donne les clés de signature, et l'identifiant du client |
| `GroupsClaim` | `Oidc` : la *claim* des groupes, `groups` par défaut |
| `LocalUser` | `Local` : `Id`, `Name`, `Email` et `Roles` (sans le préfixe) de l'utilisateur fictif |

| Mode | Identité |
|---|---|
| `Oidc` | Jeton `Authorization: Bearer` émis par Authentik, vérifié par `JwtBearer` : signature, émetteur, audience, expiration. Claims `sub`, `name` (ou `preferred_username`), `email`, groupes |
| `ForwardAuth` | En-têtes posés par Authentik via le middleware *forward-auth* de Traefik : `X-authentik-uid`, `-name` (ou `-username`), `-email`, `-groups` (séparés par `|`). **Ils ne sont fiables qu'à deux conditions** : une NetworkPolicy ne laisse que Traefik joindre l'app, **et** chaque route de Traefik vers l'app applique le middleware *forward-auth*, dont `authResponseHeaders` liste les cinq en-têtes lus (`uid`, `name`, `username`, `email`, `groups`) pour que leurs valeurs remplacent celles du client. Une route sans ce middleware (un *webhook* public, par exemple) laisserait un client se déclarer n'importe qui |
| `Local` | L'utilisateur fictif de `LocalUser`, pour chaque requête. **Refusé hors de l'environnement `Local`** : l'app ne démarre pas |

Une configuration manquante ou dangereuse arrête l'app au démarrage : mode absent, `Application` vide ou mal formée, `Authority` hors https ou `Audience` vide en `Oidc`, mode `Local` hors de l'environnement `Local`, `LocalUser:Id` vide en `Local`. La configuration est lue après la construction de l'app (`Build()`), puis validée au démarrage : l'hôte et les tests peuvent encore la surcharger.

En local, `appsettings.Local.json` choisit `Local` et décrit l'utilisateur ; changer ses rôles montre l'app telle qu'un autre profil la voit. L'impersonation (`X-Impersonate-User`) arrive avec la version suivante.
