# libs

Bibliothèques communes de l'écosystème `services`, en monorepo. Chaque paquet a son propre tag (`node-v1.2.0`…) et sa propre version.

| Dossier | Contenu |
|---|---|
| `node/` | Espace de travail pnpm : `@marblestudio/ui` (thèmes et composants), et bientôt le *playground* de thèmes |

## Node

Node 24 au moins et pnpm (version figée par `packageManager` dans `node/package.json`).

```powershell
cd node
pnpm install
pnpm lint; pnpm typecheck; pnpm test; pnpm build
```

La publication sur npm arrive en phase 6, par la CI. D'ici là, un projet utilise `@marblestudio/ui` par un lien vers sa copie locale de `libs`.
