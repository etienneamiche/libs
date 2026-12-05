# libs

Bibliothèques communes de l'écosystème `services`, en monorepo. Chaque paquet a son propre tag (`node-v1.2.0`…) et sa propre version.

| Dossier | Contenu |
|---|---|
| `node/ui` | `@marblestudio/ui` : thèmes, palettes et composants |
| `node/playground` | Le *playground* de thèmes : tous les composants, dans chaque thème, palette et mode |

## Node

Node 24 au moins et pnpm (version figée par `packageManager` dans `node/package.json`).

```powershell
cd node
pnpm install
pnpm lint; pnpm typecheck; pnpm test; pnpm build
```

Le *playground* utilise `@marblestudio/ui` compilé : `typecheck`, `test` et `dev` compilent `ui` d'abord, même sur un clone neuf.

## Playground

```powershell
cd node
pnpm dev
```

La page affiche tous les composants de `@marblestudio/ui`. La barre du haut choisit le thème, sa palette et le mode (clair, sombre ou celui du système) : c'est là qu'on relit un design avant de le livrer.

La publication sur npm arrive en phase 6, par la CI. D'ici là, un projet utilise `@marblestudio/ui` par un lien vers sa copie locale de `libs`.
