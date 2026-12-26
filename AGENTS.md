# libs

Bibliothèques communes de l'écosystème services : @marblestudio/ui (thèmes, playground) et MarbleStudio.Hosting

## Spécificités de ce projet

- **Monorepo par écosystème** : `node/` est un espace de travail pnpm (`@marblestudio/ui`, et le *playground* `node/playground`, lancé par `pnpm dev`, jamais publié sur npm mais **servi publiquement** par GitHub Pages : aucune donnée interne dans la galerie). `dotnet/` accueille les paquets .NET (`MarbleStudio.Hosting` sur nuget.org, et `MarbleStudio.Migrator`, publié en image sur GHCR ; solution `MarbleStudio.slnx`), vérifiés en fin de tour par le module `dotnet` du harness (`dotnet format` et build) ; `python/` est en réserve. Chaque paquet a sa version et son tag, `<paquet>-v<version>` (`ui-v0.1.0`, `hosting-v0.1.0`, `migrator-v0.1.0`), déclaré dans `release.json` : le tag déclenche sa publication par `.github/workflows/publish.yml`, géré par le harness.
- **Un paquet publié se charge sans bundler** : il se compile en `NodeNext`, ses imports relatifs portent l'extension `.js`, et `pnpm build` vérifie que le résultat se charge sous Node (`test:dist`).
- **Les contrôles de fin de tour du module `react` visent `node/`** : Biome et `pnpm typecheck`. Les tests et le build n'en font pas partie : après une modification, lancer `pnpm test` et `pnpm build` dans `node/`. Le *playground* utilise le `dist/` de `ui` : `typecheck`, `test` et `dev` compilent donc `ui` d'abord (`pnpm build:ui`). `scripts/launch.ps1` lance le *playground*.
- **Les tests .NET ne font pas partie des contrôles de fin de tour** : après une modification dans `dotnet/`, lancer `dotnet test --solution MarbleStudio.slnx` (Microsoft.Testing.Platform, déclaré dans `dotnet/global.json`). Les tests de `MarbleStudio.Migrator` qui migrent une vraie base demandent un PostgreSQL local (`MIGRATOR_TEST_CONNECTION_STRING`, voir son README) et sont ignorés sans lui : les lancer avec Postgres après toute modification du migrateur, et avant de fusionner une PR de Renovate qui monte `dbup-postgresql` (il apporte Npgsql), car `checks.yml` les ignore aussi. `dotnet/.editorconfig` impose les fins de ligne LF, comme `.gitattributes`.
- **Les fichiers de `ui/src/components/` gardent les noms de shadcn** (`dropdown-menu.tsx`), en kebab-case : `node/biome.json` l'autorise pour ce dossier seulement.
- **Un thème** est un design complet : ses règles ciblent les `data-slot` et `data-variant` des composants (pas de `!important`), et ses palettes, déclarées dans `ui/src/themes/catalog.ts`, définissent toutes les variables de `styles.css` en oklch, en clair et en sombre. Le test des thèmes exige 4,5:1 pour chaque paire de `textPairs` et 3:1 pour `edgePairs` (`ui/src/themes/themeTools.ts`) ; un composant qui pose un texte sur un fond nouveau ajoute la paire. Chaque design est relu avec le skill `impeccable` avant sa PR.

## Conventions communes

Ce fichier appartient au projet. Les règles communes à tous les projets sont importées ci-dessous et gérées par le harness : ne pas les recopier ici.

@.harness/conventions/core.md
