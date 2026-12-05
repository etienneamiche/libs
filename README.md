# libs

Bibliothèques communes de l'écosystème `services`, en monorepo. Chaque paquet a son propre tag (`node-v1.2.0`…) et sa propre version.

| Dossier | Contenu |
|---|---|
| `node/ui` | `@marblestudio/ui` : thèmes, composants et outils de thème |
| `node/playground` | Le *playground* de thèmes : tous les composants, et un éditeur de thème avec export |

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

La page affiche tous les composants de `@marblestudio/ui` dans le thème choisi, en clair ou en sombre. Le panneau de droite règle chaque variable de couleur par ses composantes oklch, et montre en direct le contraste de chaque paire texte/fond. **Copier le CSS** ou **Télécharger** donne le fichier du thème complet : il remplace tel quel `node/ui/src/themes/<thème>.css`, et le projet qui utilise `libs` par lien le reçoit à son prochain build.

La publication sur npm arrive en phase 6, par la CI. D'ici là, un projet utilise `@marblestudio/ui` par un lien vers sa copie locale de `libs`.
