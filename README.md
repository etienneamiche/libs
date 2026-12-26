# libs

Bibliothèques communes de l'écosystème `services`, en monorepo. Chaque paquet a sa propre version et son propre tag (`ui-v0.1.0`, `hosting-v0.1.0`, `migrator-v0.1.0`).

| Dossier | Contenu |
|---|---|
| `node/ui` | `@marblestudio/ui` : thèmes, palettes et composants |
| `node/playground` | Le *playground* de thèmes : tous les composants, dans chaque thème, palette et mode. [En ligne](https://etienneamiche.github.io/libs/), republié à chaque fusion dans `main` |
| `dotnet/src/MarbleStudio.Hosting` | `MarbleStudio.Hosting` : le socle des backends .NET (logs, OpenTelemetry, erreurs, validation, sondes, OpenAPI, `ServiceResult`, authentification, permissions et impersonation) |
| `dotnet/src/MarbleStudio.Migrator` | `MarbleStudio.Migrator` : l'exécutable de migration commun (DbUp, PostgreSQL), publié en image sur GHCR |

## Node

Node 24 au moins et pnpm (version figée par `packageManager` dans `node/package.json`).

```powershell
cd node
pnpm install
pnpm lint; pnpm typecheck; pnpm test; pnpm build
```

Le *playground* utilise `@marblestudio/ui` compilé : `typecheck`, `test` et `dev` compilent `ui` d'abord, même sur un clone neuf.

## .NET

Le SDK .NET 11 (version figée par `dotnet/global.json`).

```powershell
cd dotnet
dotnet format MarbleStudio.slnx --verify-no-changes; dotnet build MarbleStudio.slnx; dotnet test --solution MarbleStudio.slnx
```

Les tests tournent sur Microsoft.Testing.Platform (`global.json`), d'où `--solution`. Le mode d'emploi de chaque paquet est dans son README : [Hosting](dotnet/src/MarbleStudio.Hosting/README.md), [Migrator](dotnet/src/MarbleStudio.Migrator/README.md). Les tests du migrateur qui migrent une vraie base demandent un PostgreSQL local (Docker) et sont ignorés sans lui.

## Playground

```powershell
cd node
pnpm dev
```

La page affiche tous les composants de `@marblestudio/ui`. La barre du haut choisit le thème, sa palette et le mode (clair, sombre ou celui du système) : c'est là qu'on relit un design avant de le livrer.

## Publier un paquet

Les paquets sont déclarés dans `release.json` : `ui` sur npm, `hosting` sur nuget.org, `migrator` en image sur GHCR (`ghcr.io/etienneamiche/marblestudio-migrator`).

1. Monter la version dans le manifeste du paquet (`node/ui/package.json`, ou `<Version>` du `.csproj`), par une PR.
2. Après sa fusion, poser sur `main` le tag `<paquet>-v<version>` (`ui-v0.2.0`) et le pousser.
3. `.github/workflows/publish.yml` vérifie le paquet (lint, types, tests, build), refuse une version qui diffère du manifeste, puis le publie sans jeton stocké : par *trusted publishing* sur npm et nuget.org, par le jeton du workflow sur GHCR. Sur npm, la version attend l'approbation du mainteneur sur npmjs.com. Une image poussée la première fois sur GHCR est privée : la rendre publique dans les réglages du paquet, sur GitHub.

Le workflow vient du harness : sa logique vit dans le workflow réutilisable `publish-libs.yml` du harness, épinglé sur la version installée. Tant que les registres ne font pas confiance à `publish.yml`, un projet utilise ces paquets par un lien vers sa copie locale de `libs` (référence de projet côté .NET).
