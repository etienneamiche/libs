# @marblestudio/ui

Thèmes et composants communs de l'écosystème `services`, sur Tailwind v4 et les variables de shadcn/ui.

## Utiliser un thème

Dans la feuille principale de l'app, la base puis **un seul** thème :

```css
@import "@marblestudio/ui/styles.css";
@import "@marblestudio/ui/themes/tech.css";
```

| Thème   | Pour                                       |
| ------- | ------------------------------------------ |
| `tech`  | Outils techniques, admin, tableaux de bord |
| `app`   | Applications classiques                    |
| `spare` | Réserve, pour un troisième usage           |

Chaque thème définit les variables de shadcn en oklch, en clair (`:root`) et en sombre (classe `dark` sur un ancêtre, en général `<html>`). Un test vérifie qu'aucun n'en oublie une, et que chaque paire texte/fond de la liste `textPairs` garde un contraste d'au moins 4,5:1. Une nouvelle combinaison utilisée par un composant s'ajoute à cette liste.

`@marblestudio/ui/theme-tools` expose ces règles au _playground_ et aux outils : `readThemeVariables` et `writeThemeVariables` (les variables d'un mode, lues ou réécrites sans toucher au reste du fichier), `parseOklch` et `formatOklch`, `contrastRatio`, `textPairs` et `minTextContrast`, avec les types `ThemeMode` et `Oklch`.

## Composants

Les composants de base de shadcn/ui, dans le thème importé : `Alert`, `Badge`, `Button`, `Card`, `Dialog`, `DropdownMenu`, `Input`, `Label`, `Separator`, `Skeleton`, `Textarea`, `Toaster` (et `toast`), `Tooltip`. `DropdownMenu` a aussi ses cases à cocher, ses boutons radio et ses sous-menus. Les animations viennent de `tw-animate-css`, importé par `styles.css`.

```tsx
import { Button, FeedbackButton } from '@marblestudio/ui';
```

Aucun texte n'est écrit en dur : un libellé ou un texte lu par un lecteur d'écran passe par une prop (`closeLabel` de `DialogContent`, `containerLabel` et `closeLabel` de `Toaster`, par exemple), traduit par l'app.

**`FeedbackButton`**, le bouton de signalement (cadrage §10) : sans `onReport`, il reste indisponible, et `unavailableReason` explique pourquoi, au survol, au focus, au clic ou au toucher, et aux lecteurs d'écran. Il ne soumet jamais un formulaire. Le service `feedback` lui donnera son `onReport`.

## Utilitaire

`cn(...)` assemble des classes Tailwind, et la dernière l'emporte en cas de conflit.
