# Architecture — libs

## Vue d'ensemble

Les bibliothèques communes de l'écosystème `services`, en un seul dépôt public. Chaque écosystème a son dossier et son outillage : `node/` aujourd'hui, `dotnet/` et `python/` en phase 6. Les paquets se publient sur npm, nuget.org et PyPI par la CI, à partir de la phase 6 ; d'ici là, un projet les utilise par un lien vers sa copie locale de `libs`.

## Composants

| Paquet | Dossier | Rôle |
|---|---|---|
| `@marblestudio/ui` | `node/ui` | Feuille de base Tailwind v4, thèmes `tech`, `app` et `spare` (variables shadcn en oklch), composants shadcn/ui communs, bouton de signalement `FeedbackButton`, utilitaire `cn` |

Une app importe `@marblestudio/ui/styles.css`, puis **un seul** thème. Les composants du paquet sont compilés dans `dist/`, et `styles.css` déclare ce dossier comme source de classes pour que Tailwind les génère dans l'app.

## Choix techniques

| Choix | Pourquoi | Écarté |
|---|---|---|
| **Un monorepo par écosystème** (`node/`, puis `dotnet/` et `python/`), un tag par paquet | Chaque outillage reste natif (pnpm, dotnet, uv), et un paquet se publie sans attendre les autres | Un dépôt par paquet : trop de dépôts à tenir pour un seul mainteneur |
| **Espace de travail pnpm**, version figée par `packageManager` | pnpm installe vite et sans doublons, et respecte lui-même la version du projet | npm (lent, liens fantômes) ; corepack, que Node 25+ ne livre plus |
| **Compilation `tsc` en `NodeNext`**, imports relatifs en `.js` | Le paquet publié se charge sous Node sans bundler, y compris dans les tests des apps ; `pnpm build` le vérifie | Vite en mode bibliothèque : un outil de plus, pour un paquet sans assets |
| **CSS livré en source** (`styles.css`, `themes/*.css`) | Tailwind v4 compile dans l'app ; `@source "../dist"` lui fait générer les classes des composants | Un CSS précompilé : il figerait les classes et doublerait celles de l'app |
| **Variables shadcn en oklch**, un thème = un fichier | Les couleurs se règlent par luminance, chroma et teinte, ce que le *playground* exploite ; un thème s'échange sans toucher aux composants | HSL, dont la luminance perçue varie d'une teinte à l'autre |
| **Test des thèmes** : variables complètes, oklch, contraste de 4,5:1 sur la liste `textPairs` | Un thème modifié dans le *playground* ne peut pas casser une app ni l'accessibilité | Une relecture à l'œil |
| **Composants shadcn/ui copiés dans le paquet**, sur `radix-ui` | Une seule copie pour toutes les apps : une correction se propage par une version | Le CLI shadcn dans chaque app : autant de copies divergentes |
| **Aucun texte en dur** : libellés et textes lus par un lecteur d'écran passent par des props | Les apps traduisent avec react-i18next ; le paquet n'impose pas de langue | Des textes anglais par défaut, qui fuiraient dans une app française |
| **`FeedbackButton` indisponible par `aria-disabled`** tant que `feedback` n'existe pas, sa raison en description accessible et en infobulle qui s'ouvre aussi au clic | Un bouton `disabled` ne reçoit ni survol, ni focus, ni toucher : rien n'expliquerait pourquoi il est indisponible | Masquer le bouton, ce qui cacherait la fonction à venir |
| **Animations par `tw-animate-css`**, importé par `styles.css` | Les composants shadcn s'en servent pour ouvrir et fermer dialogues, menus et infobulles ; c'est la bibliothèque que shadcn recommande pour Tailwind v4 | `tailwindcss-animate`, un plugin JavaScript que Tailwind v4 ne charge plus par défaut |
| **Tests** : Vitest, Testing Library et jsdom, sur le comportement (rôles, noms accessibles) | Conventions du module `react` du harness | Les instantanés (snapshots), qui figent la structure |

## Données

Aucune : ce sont des bibliothèques.

## Décisions

Les décisions importantes sont consignées dans `docs/adr/`, une par fichier.
