# Architecture — libs

## Vue d'ensemble

Les bibliothèques communes de l'écosystème `services`, en un seul dépôt public. Chaque écosystème a son dossier et son outillage : `node/` aujourd'hui, `dotnet/` et `python/` en phase 6. Les paquets se publient sur npm, nuget.org et PyPI par la CI, à partir de la phase 6 ; d'ici là, un projet les utilise par un lien vers sa copie locale de `libs`.

## Composants

| Paquet | Dossier | Rôle |
|---|---|---|
| `@marblestudio/ui` | `node/ui` | Feuille de base Tailwind v4, thèmes `tech`, `app` et `spare` (variables shadcn en oklch), utilitaire `cn` ; les composants communs arrivent ensuite |

Une app importe `@marblestudio/ui/styles.css`, puis **un seul** thème. Les composants du paquet sont compilés dans `dist/`, et `styles.css` déclare ce dossier comme source de classes pour que Tailwind les génère dans l'app.

## Données

Aucune : ce sont des bibliothèques.

## Décisions

Les décisions importantes sont consignées dans `docs/adr/`, une par fichier.
