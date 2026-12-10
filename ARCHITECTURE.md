# Architecture — libs

## Vue d'ensemble

Les bibliothèques communes de l'écosystème `services`, en un seul dépôt public. Chaque écosystème a son dossier et son outillage : `node/` et `dotnet/`, `python/` en réserve. Les paquets se publient sur npm et nuget.org, et l'exécutable de migration en image sur GHCR, par la CI, à chaque tag `<paquet>-v<version>` (PyPI avec le premier paquet Python) ; tant que les registres ne font pas confiance au workflow de publication, un projet les utilise par un lien vers sa copie locale de `libs`.

## Composants

| Paquet | Dossier | Rôle |
|---|---|---|
| `@marblestudio/ui` | `node/ui` | Feuille de base Tailwind v4, thèmes `tech`, `app` et `spare` avec leurs palettes, catalogue des thèmes et hook `useAppearance`, composants shadcn/ui communs, bouton de signalement `FeedbackButton`, utilitaire `cn` |
| `@marblestudio/playground` (privé) | `node/playground` | App Vite : la galerie des composants, dans chaque thème, palette et mode |
| `MarbleStudio.Migrator` (image `marblestudio-migrator`) | `dotnet/src/MarbleStudio.Migrator` | Exécutable de migration commun des apps : applique sur PostgreSQL, avec DbUp, les scripts `NNNN.<issue>.<slug>.sql` d'un dossier, une transaction par script, et les note dans `public.schema_versions` |
| `MarbleStudio.Hosting` | `dotnet/src/MarbleStudio.Hosting` | Socle des backends .NET 11 : logs JSON, OpenTelemetry (export à la demande), Problem Details, identifiant de trace, validation FluentValidation des minimal APIs (filtre de route, `WithFluentValidation`), sondes `/healthz` et `/ready`, OpenAPI et Scalar en local, `ServiceResult` et sa traduction en `TypedResults` |

Côté .NET, une app appelle `builder.AddMarbleStudioDefaults()` puis `app.UseMarbleStudioDefaults()` : la première enregistre les services, la seconde pose le pipeline HTTP (exceptions, en-tête `X-Trace-Id`, sondes, OpenAPI), avant les routes de l'app, qui se valident par `WithFluentValidation()` sur leur groupe. Le paquet est testé par une app en mémoire (`TestServer`) qui l'utilise comme une vraie app.

Le migrateur se configure par l'environnement (chaîne de connexion, dossier des scripts) et vérifie tout le dossier avant de se connecter. Une app ne l'appelle pas en code : son image de migration part de l'image du migrateur et y copie ses scripts dans `/migrations`. Il est testé contre un PostgreSQL local, une base jetable par test.

Une app importe `@marblestudio/ui/styles.css`, puis **un seul** thème, fixé à sa création. `useAppearance` pose sur `<html>` le thème (`data-theme`), la palette (`data-palette`) et la classe `dark`, et retient le choix de l'utilisateur dans le navigateur. Les composants du paquet sont compilés dans `dist/`, et `styles.css` déclare ce dossier comme source de classes pour que Tailwind les génère dans l'app.

## Choix techniques

| Choix | Pourquoi | Écarté |
|---|---|---|
| **Un monorepo par écosystème** (`node/`, puis `dotnet/`, et `python/` en réserve), un tag par paquet | Chaque outillage reste natif (pnpm, dotnet, uv), et un paquet se publie sans attendre les autres | Un dépôt par paquet : trop de dépôts à tenir pour un seul mainteneur |
| **Publication par tag** `<paquet>-v<version>`, déclaré dans `release.json`, par le workflow réutilisable du harness et *trusted publishing* (OIDC) | Aucun jeton à stocker ni à renouveler ; la vérification tourne sans droit de publication, et la logique se met à jour avec le harness | Un jeton d'API par registre dans les secrets du dépôt ; une publication depuis le poste |
| **Espace de travail pnpm**, version figée par `packageManager` | pnpm installe vite et sans doublons, et respecte lui-même la version du projet | npm (lent, liens fantômes) ; corepack, que Node 25+ ne livre plus |
| **Compilation `tsc` en `NodeNext`**, imports relatifs en `.js` | Le paquet publié se charge sous Node sans bundler, y compris dans les tests des apps ; `pnpm build` le vérifie | Vite en mode bibliothèque : un outil de plus, pour un paquet sans assets |
| **CSS livré en source** (`styles.css`, `themes/*.css`) | Tailwind v4 compile dans l'app ; `@source "../dist"` lui fait générer les classes des composants | Un CSS précompilé : il figerait les classes et doublerait celles de l'app |
| **Un thème = un design complet** (forme, typographie, densité) : des règles CSS qui ciblent les `data-slot` et `data-variant` des composants shadcn, sans `!important` ni couche | Trois thèmes radicalement différents sur les mêmes composants : une correction de composant profite aux trois. Hors couche, ces règles l'emportent sur les utilitaires Tailwind, rangés dans des couches | Un jeu de composants par thème, trois copies à tenir ; de simples variables de couleur, qui ne changent pas la forme |
| **Palettes par `data-palette`**, en oklch, chacune en clair et en sombre ; la liste des thèmes et de leurs palettes vit dans `catalog.ts` | La palette se change dans l'app sans recharger de feuille ; le catalogue type les noms et donne la palette par défaut | Une feuille par palette, à charger à la demande |
| **Import des thèmes shadcn standard** (`pnpm import:palette`), pour `spare` seulement : conversion en oklch, variables manquantes déduites, contrastes ajustés et listés | Les thèmes du marché (shadcn, tweakcn, templates Tailwind) deviennent des palettes sans réécriture, et passent le même test que les autres | Une conversion à la main, couleur par couleur ; un format de thème à nous, que rien d'autre ne produit |
| **Polices par Fontsource**, dépendances du paquet et importées par le thème qui s'en sert | Hébergées avec l'app, sans appel à un service tiers ; un thème n'embarque que ses polices | Google Fonts : un appel tiers depuis le front |
| **Test des thèmes**, pour chaque palette en clair et en sombre : variables complètes, oklch, contraste de 4,5:1 sur `textPairs` et de 3:1 sur `edgePairs` (bords des champs) | Une palette ajoutée ou retouchée ne peut pas casser une app ni l'accessibilité | Une relecture à l'œil |
| **Relecture de chaque design par le skill `impeccable`** (critique et audit) avant sa PR | Le test mesure les contrastes ; la relecture voit la forme, le focus, les états et la fidélité à la référence | La relecture du diff seule, aveugle au rendu |
| **Composants shadcn/ui copiés dans le paquet**, sur `radix-ui` | Une seule copie pour toutes les apps : une correction se propage par une version | Le CLI shadcn dans chaque app : autant de copies divergentes |
| **Aucun texte en dur** : libellés et textes lus par un lecteur d'écran passent par des props | Les apps traduisent avec react-i18next ; le paquet n'impose pas de langue | Des textes anglais par défaut, qui fuiraient dans une app française |
| **`FeedbackButton` indisponible par `aria-disabled`** tant que `feedback` n'existe pas, sa raison en description accessible et en infobulle qui s'ouvre aussi au clic | Un bouton `disabled` ne reçoit ni survol, ni focus, ni toucher : rien n'expliquerait pourquoi il est indisponible | Masquer le bouton, ce qui cacherait la fonction à venir |
| **Animations par `tw-animate-css`**, importé par `styles.css` | Les composants shadcn s'en servent pour ouvrir et fermer dialogues, menus et infobulles ; c'est la bibliothèque que shadcn recommande pour Tailwind v4 | `tailwindcss-animate`, un plugin JavaScript que Tailwind v4 ne charge plus par défaut |
| ***Playground* maison** (cadrage §11) : une page, la galerie des composants et une barre thème, palette, mode | Il montre les composants tels qu'une app les reçoit, avec le même `useAppearance` | Storybook : lourd pour une seule page de relecture |
| **`MarbleStudio.Hosting` en deux appels**, `AddMarbleStudioDefaults` et `UseMarbleStudioDefaults` | ASP.NET Core sépare l'enregistrement des services et le pipeline HTTP : un seul appel ne peut pas poser les deux | Un `WebApplicationBuilder` maison, qui cacherait l'API standard |
| **Validation par un filtre de route**, posé par `WithFluentValidation()` sur un groupe : les paramètres qui ont un `IValidator<T>` sont repérés une fois, à la construction de la route, et le 400 `HttpValidationProblemDetails` est annoncé dans OpenAPI sur ces seules routes. Une route hors du groupe n'est pas validée | Les minimal APIs n'ont pas de filtre global : le groupe de routes de l'app en tient lieu, explicite dans `Program.cs`. FluentValidation n'entretient plus son intégration automatique à ASP.NET Core | `SharpGrip.FluentValidation.AutoValidation`, une dépendance tierce pour quelques lignes ; la validation intégrée des minimal APIs (`AddValidation`), qui ne lit que les attributs DataAnnotations, alors que les conventions retiennent FluentValidation |
| **`ServiceResult<T>` maison**, erreurs typées par `ServiceErrorKind` | Un cas prévu n'est pas une exception (conventions) ; le type est petit et ne dépend de rien | `ErrorOr`, `FluentResults` : plus larges que le besoin, et une dépendance de plus dans chaque app |
| **Un migrateur commun, publié en image**, que chaque app dérive en y copiant ses scripts | Une seule version de DbUp à tenir, aucun code de migration dans les apps ; l'image se lance telle quelle dans un Job de pré-déploiement | Un projet `Migrations` par app (première version de l'ADR 0001 de `template-dotnet`), autant de copies du même code |
| **Une transaction par script, variables DbUp désactivées, journal `public.schema_versions`** | Un script qui échoue n'est pas appliqué à moitié ; un script s'exécute tel qu'il est écrit (`$...$` compris). Le nom du journal est un contrat avec toutes les bases : le changer ferait réappliquer chaque script | Une transaction pour toute la série : un échec annulerait aussi les scripts justes ; le journal par défaut de DbUp (`schemaversions`), hors de la convention snake_case |
| **Image construite depuis `dotnet/`, avec un fichier de règles d'analyse vide** | Le contexte retrouve `Directory.Build.props` et les versions centrales ; les règles du harness vivent hors du contexte, et les analyseurs ont déjà tourné dans la vérification du workflow | Un contexte à la racine du dépôt, qui emporterait `node/` |
| **Tests .NET** : xUnit v3 sur Microsoft.Testing.Platform, Shouldly, `TestServer` | Conventions du module `dotnet` ; xUnit v3 tourne sur Microsoft.Testing.Platform, que `dotnet test` n'emploie que s'il est déclaré dans `global.json` | Microsoft.NET.Test.Sdk et VSTest, l'ancien lanceur |
| **Tests** : Vitest, Testing Library et jsdom, sur le comportement (rôles, noms accessibles) | Conventions du module `react` du harness | Les instantanés (snapshots), qui figent la structure |

## Données

Aucune base à soi : ce sont des bibliothèques. Le migrateur tient le schéma des bases des apps : il crée et alimente leur table `public.schema_versions` (nom du script, date d'application).

## Décisions

Les décisions importantes sont consignées dans `docs/adr/`, une par fichier.
