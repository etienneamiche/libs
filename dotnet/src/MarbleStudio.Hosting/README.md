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

Le code vérifie des **permissions**, jamais des rôles. Les rôles viennent des groupes Authelia nommés `<Application>-<rôle>` (`factures-admin` donne le rôle `admin`) ; les autres groupes sont ignorés. `Application` s'écrit en minuscules, chiffres et tirets simples, comme les groupes. Le préfixe ne distingue pas `notes` de `notes-pro` : dans `notes`, le groupe `notes-pro-admin` donne le rôle `pro-admin`, sans effet tant que la table de `notes` ne déclare pas ce rôle. La table ci-dessus donne les permissions de chaque rôle, et chaque permission qu'elle nomme reçoit sa *policy* : `RequirePermission` répond 403 (Problem Details) sans elle. Une route qui exige une permission absente de la table empêche l'app de démarrer. Sans utilisateur, la réponse est un 401 (Problem Details).

OpenAPI annonce le 401 et le 403 des routes `RequirePermission`, et le 401 de `MapCurrentUser`. Pour les autres routes protégées par la règle par défaut, `ProducesAuthProblems()` sur leur groupe annonce le 401, que le client généré du front connaît alors.

`ICurrentUser`, injecté dans un *handler*, est le seul accès à l'identité : `Id`, `Name` (l'identifiant à défaut), `Email`, `Roles`, `Permissions`, `HasPermission(…)`, et pour l'impersonation `IsImpersonated` et `RealUser`. Sur une route anonyme, `IsAuthenticated` vaut `false` et `Id` lève une exception. `MapCurrentUser()` répond `CurrentUserResponse` : l'identifiant, le nom, l'email, les rôles et les permissions, triés, et `impersonatedBy`.

Le mode se choisit dans la configuration, section `MarbleStudio:Auth` :

| Clé | Rôle |
|---|---|
| `Mode` | `Oidc`, `ForwardAuth` ou `Local` |
| `Application` | Préfixe des groupes Authelia de l'app |
| `Authority`, `Audience` | `Oidc` : l'émetteur Authelia (https), dont le document de découverte donne les clés de signature, et l'identifiant du client |
| `GroupsClaim` | `Oidc` : la *claim* des groupes, `groups` par défaut |
| `LocalUser` | `Local` : `Id`, `Name`, `Email` et `Roles` (sans le préfixe) de l'utilisateur fictif |
| `LocalDirectory` | `Local` : l'annuaire fictif de l'impersonation (voir plus bas) |

| Mode | Identité |
|---|---|
| `Oidc` | Jeton `Authorization: Bearer` émis par Authelia, vérifié par `JwtBearer` : signature, émetteur, audience, expiration. Claims `sub`, `name` (ou `preferred_username`), `email`, groupes |
| `ForwardAuth` | En-têtes posés par Authelia via le middleware *forward-auth* de Traefik : `Remote-User` (l'identifiant), `Remote-Name`, `Remote-Email`, `Remote-Groups` (séparés par des virgules). **Ils ne sont fiables qu'à deux conditions** : une NetworkPolicy ne laisse que Traefik joindre l'app, **et** chaque route de Traefik vers l'app applique le middleware *forward-auth*, dont `authResponseHeaders` liste ces quatre en-têtes pour que leurs valeurs remplacent celles du client. Un en-tête reçu deux fois est refusé (401). Une route sans ce middleware (un *webhook* public, par exemple) laisserait un client se déclarer n'importe qui |
| `Local` | L'utilisateur fictif de `LocalUser`, pour chaque requête. **Refusé hors de l'environnement `Local`** : l'app ne démarre pas |

En `ForwardAuth`, l'identifiant est le nom du compte : renommer un compte dans Authelia en fait un autre utilisateur. En `Oidc`, c'est le `sub` d'Authelia, un identifiant opaque : une app qui passe d'un mode à l'autre ne reconnaît plus ses utilisateurs.

Le mode `Oidc` n'a pas encore été essayé avec Authelia, dont les jetons d'accès sont opaques par défaut : le client doit y demander des jetons JWT, avec les *claims* ci-dessus.

Une configuration manquante ou dangereuse arrête l'app au démarrage : mode absent, `Application` vide ou mal formée, `Authority` hors https ou `Audience` vide en `Oidc`, mode `Local` hors de l'environnement `Local`, `LocalUser:Id` vide en `Local`, `Id` vide ou répété dans `LocalDirectory` en `Local`. La configuration est lue après la construction de l'app (`Build()`), puis validée au démarrage : l'hôte et les tests peuvent encore la surcharger.

En local, `appsettings.Local.json` choisit `Local` et décrit l'utilisateur ; changer ses rôles montre l'app telle qu'un autre profil la voit, et l'impersonation le fait sans redémarrer.

## Impersonation

Un utilisateur qui a la permission `Users.Impersonate` (`Impersonation.Permission`, à accorder à un rôle de la table) agit en tant qu'un autre en envoyant l'en-tête `X-Impersonate-User: <id>` (`Impersonation.Header`). Le front le fait pour « Naviguer en tant que… ».

```csharp
builder.AddMarbleStudioDefaults(options => options.UseAuthentication(roles => roles
    .Role("admin", Permissions.InvoicesRead, Impersonation.Permission)
    .Role("lecteur", Permissions.InvoicesRead)));

// …
api.MapCurrentUser();                                   // GET /api/me : l'utilisateur effectif, et le réel
api.MapUserDirectory();                                 // GET /api/users?search=&limit= : les utilisateurs à choisir
```

- **L'utilisateur visé vient d'un annuaire** (`IUserDirectory`), qui donne ses rôles dans l'app : les permissions, les *policies* et `ICurrentUser` sont alors les siens, sur toute la requête. **Une impersonation ne donne jamais `Users.Impersonate`**, même à un utilisateur qui l'a.
- `ICurrentUser.IsImpersonated` indique une impersonation, `ICurrentUser.RealUser` donne l'utilisateur connecté (le même que l'effectif sans impersonation). `MapCurrentUser()` le renvoie dans `impersonatedBy`, `null` sans impersonation : le front en tire son bandeau.
- **Chaque requête impersonnée est journalisée** (`Information`) avec les deux identifiants, qui suivent aussi ses autres logs (portée `UserId` et `RealUserId`) et sa trace (`enduser.id`, `marblestudio.real_user.id`). Une tentative sans la permission est journalisée en `Warning`.
- Réponses (Problem Details) : **403** sans la permission, **400** pour un utilisateur inconnu de l'annuaire, **501** sans annuaire. L'en-tête est ignoré sur une requête anonyme, et quand il désigne l'utilisateur connecté.
- `MapUserDirectory()` cherche dans l'identifiant, le nom et l'email, sans tenir compte de la casse, et trie par nom ; `limit` va de 1 à 100 (20 par défaut). Elle exige `Users.Impersonate` : sans rôle qui l'accorde, l'app ne démarre pas.

**L'annuaire** : en mode `Local`, celui de la configuration, `MarbleStudio:Auth:LocalDirectory`, une liste d'utilisateurs fictifs décrits comme `LocalUser` (`Id`, `Name`, `Email`, `Roles` sans le préfixe). Un `Id` vide ou répété arrête l'app au démarrage.

```json
"LocalDirectory": [
  { "Id": "alice", "Name": "Alice Martin", "Roles": [ "lecteur" ] },
  { "Id": "bob", "Name": "Bob Durand", "Email": "bob@example.test", "Roles": [ "admin" ] }
]
```

Dans les autres modes, l'app enregistre son `IUserDirectory` (`builder.Services.AddSingleton<IUserDirectory, …>()`). L'annuaire commun aux apps viendra en phase 11 ; d'ici là, l'impersonation n'existe qu'en local.
