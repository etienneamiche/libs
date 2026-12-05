# libs

Bibliothèques communes de l'écosystème services : @marblestudio/ui, thèmes et playground

## Spécificités de ce projet

- **Monorepo par écosystème** : `node/` est un espace de travail pnpm (`@marblestudio/ui`, et le *playground* `node/playground`, privé, lancé par `pnpm dev`). `dotnet/` et `python/` viendront en phase 6. Chaque paquet a sa version et son tag (`node-v1.2.0`…).
- **Un paquet publié se charge sans bundler** : il se compile en `NodeNext`, ses imports relatifs portent l'extension `.js`, et `pnpm build` vérifie que le résultat se charge sous Node (`test:dist`).
- **Les contrôles de fin de tour du module `react` visent `frontend/`** et ne voient pas `node/` : après une modification, lancer soi-même `pnpm lint`, `pnpm typecheck`, `pnpm test` et `pnpm build` dans `node/`. Le *playground* utilise le `dist/` de `ui` : `typecheck`, `test` et `dev` compilent donc `ui` d'abord (`pnpm build:ui`).
- **Les fichiers de `ui/src/components/` gardent les noms de shadcn** (`dropdown-menu.tsx`), en kebab-case : `node/biome.json` l'autorise pour ce dossier seulement.
- **Un thème** définit toutes les variables de `styles.css`, en oklch, en clair et en sombre, avec un contraste d'au moins 4,5:1 pour chaque paire texte/fond de `textPairs` (`ui/src/themes/themeTools.ts`, partagé par le test des thèmes et le *playground*). Un composant qui pose un texte sur un fond nouveau ajoute la paire à cette liste.

## Conventions communes

Ce fichier appartient au projet. Les règles communes à tous les projets sont importées ci-dessous et gérées par le harness : ne pas les recopier ici.

@.harness/agents/core.md
