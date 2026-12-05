# @marblestudio/ui

Thèmes et composants communs de l'écosystème `services`, sur Tailwind v4 et les variables de shadcn/ui.

## Utiliser un thème

Dans la feuille principale de l'app, la base puis **un seul** thème, choisi à la création :

```css
@import "@marblestudio/ui/styles.css";
@import "@marblestudio/ui/themes/tech.css";
```

| Thème   | Design                                                                                    | Palettes                                          |
| ------- | ----------------------------------------------------------------------------------------- | ------------------------------------------------- |
| `tech`  | Chamfer UI : angles coupés à 45°, mono en majuscules, grille, sans ombre                  | `aero`, `rally`, `acid`, `amber`, `braun`, `mono` |
| `app`   | Doux et éditorial : Geist, neutres zinc, pilules, grands arrondis, pied de carte encastré | `ink`, `indigo`, `emerald`, `amber`               |
| `spare` | Provisoire, en attendant son design                                                       | `default`                                         |

Un thème est un design complet : ses règles ciblent les `data-slot` et `data-variant` des composants, et il importe ses polices (Fontsource). Chaque palette existe en clair et en sombre. Un test vérifie, pour chacune, que les variables de shadcn sont toutes définies en oklch, que chaque paire texte/fond de `textPairs` garde un contraste d'au moins 4,5:1 et chaque bord de champ (`edgePairs`) 3:1.

Le thème, la palette et le mode s'appliquent par `useAppearance`, qui pose `data-theme`, `data-palette` et la classe `dark` sur `<html>` et retient le choix de l'utilisateur dans le navigateur. Le mode `system` suit celui du système :

```tsx
import { useAppearance } from '@marblestudio/ui';

const { palette, setPalette, mode, setMode } = useAppearance('tech');
```

Sans `data-theme` sur `<html>`, la feuille du thème n'agit pas, et `useAppearance` ne le pose qu'après le premier rendu : l'app l'écrit donc aussi dans son `index.html` (`<html lang="fr" data-theme="tech">`), pour que la première image soit déjà dans le thème.

`themeCatalog` liste les thèmes et leurs palettes ; `themeNames`, `defaultPalette(theme)` et `isPalette(theme, value)` en dérivent, avec les types `ThemeName`, `PaletteName` et `AppearanceMode`.

## Composants

Les composants de base de shadcn/ui, dans le thème importé : `Alert`, `Badge`, `Button`, `Card`, `Dialog`, `DropdownMenu`, `Input`, `Label`, `Separator`, `Skeleton`, `Textarea`, `Toaster` (et `toast`), `Tooltip`. `DropdownMenu` a aussi ses cases à cocher, ses boutons radio et ses sous-menus. Les animations viennent de `tw-animate-css`, importé par `styles.css`.

```tsx
import { Button, FeedbackButton } from '@marblestudio/ui';
```

Aucun texte n'est écrit en dur : un libellé ou un texte lu par un lecteur d'écran passe par une prop (`closeLabel` de `DialogContent`, `containerLabel` et `closeLabel` de `Toaster`, par exemple), traduit par l'app.

**`FeedbackButton`**, le bouton de signalement (cadrage §10) : sans `onReport`, il reste indisponible, et `unavailableReason` explique pourquoi, au survol, au focus, au clic ou au toucher, et aux lecteurs d'écran. Il ne soumet jamais un formulaire. Le service `feedback` lui donnera son `onReport`.

## Utilitaire

`cn(...)` assemble des classes Tailwind, et la dernière l'emporte en cas de conflit.
