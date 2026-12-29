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
| `spare` | Le look shadcn standard, sans couche de design                                            | `default`, et les thèmes shadcn importés          |

Un thème est un design complet (sauf `spare`, qui garde le look shadcn) : ses règles ciblent les `data-slot` et `data-variant` des composants, et il importe ses polices (Fontsource). Chaque palette existe en clair et en sombre. Un test vérifie, pour chacune, que les variables de shadcn sont toutes définies en oklch, que chaque paire texte/fond de `textPairs` garde un contraste d'au moins 4,5:1 et chaque bord de champ (`edgePairs`) 3:1.

Le thème, la palette et le mode s'appliquent par `useAppearance`, qui pose `data-theme`, `data-palette` et la classe `dark` sur `<html>` et retient le choix de l'utilisateur dans le navigateur. Le mode `system` suit celui du système. Tous les appels du hook dans la page partagent le même choix, et un changement fait dans un autre onglet est suivi. Si le navigateur bloque le stockage, le choix tient jusqu'à la fermeture de la page :

```tsx
import { useAppearance } from '@marblestudio/ui';

const { palette, setPalette, mode, setMode } = useAppearance('tech');
```

Sans `data-theme` sur `<html>`, la feuille du thème n'agit pas, et `useAppearance` ne le pose, avec la palette et le mode, qu'au premier affichage du contenu : l'app l'écrit donc aussi dans son `index.html` (`<html lang="fr" data-theme="tech">`), pour que la page soit déjà dans le thème pendant le chargement du script.

Les barres de défilement et les champs natifs suivent aussi le mode : `styles.css` pose `color-scheme` et des barres fines, aux couleurs du thème. Une classe de l'app l'emporte (`[scrollbar-width:none]` pour masquer une barre) ; les règles `::-webkit-scrollbar` sont ignorées par les navigateurs récents.

`themeCatalog` liste les thèmes et leurs palettes ; `themeNames`, `defaultPalette(theme)` et `isPalette(theme, value)` en dérivent, avec les types `ThemeName`, `PaletteName` et `AppearanceMode`.

## Importer un thème shadcn

Un thème shadcn standard (la page des thèmes de shadcn, tweakcn, ou les couleurs d'un template Tailwind) est un fichier CSS avec un bloc `:root` et un bloc `.dark`. Dans `node/` :

```powershell
pnpm import:palette --theme spare --palette ocean --from ./ocean.css
```

La commande l'ajoute comme palette `ocean` du thème `spare`, dans `src/themes/spare/palettes.css`, et inscrit son nom dans `catalog.ts`. Relancée, elle remplace la palette. Seul `spare` en accepte, parce qu'il n'a pas de couche de design : celles de `tech` et d'`app` lisent des couleurs qu'un thème shadcn ne définit pas. Elle lit l'oklch, l'hexadécimal, `rgb()`, `hsl()` et le triplet HSL nu de shadcn v3, et écrit tout en oklch. Elle déduit ce qui manque (texte sur destructif, barre latérale, graphiques), reprend `--radius` et les polices, et ajuste au plus près les couleurs dont le contraste est insuffisant : elle liste chaque ajustement. Une police nommée par le thème reste à charger dans son `index.css`. Ensuite : `pnpm lint:fix`, `pnpm test`, et un coup d'œil dans le _playground_.

## Composants

Les composants de base de shadcn/ui, dans le thème importé : `Alert`, `Badge`, `Button`, `Card`, `Checkbox`, `Dialog`, `DropdownMenu`, `Form`, `Input`, `Label`, `RadioGroup`, `Select`, `Separator`, `Skeleton`, `Switch`, `Textarea`, `Toaster` (et `toast`), `Tooltip`. `DropdownMenu` a aussi ses cases à cocher, ses boutons radio et ses sous-menus. Les animations viennent de `tw-animate-css`, importé par `styles.css`.

```tsx
import { Button, FeedbackButton } from '@marblestudio/ui';
```

Aucun texte n'est écrit en dur : un libellé ou un texte lu par un lecteur d'écran passe par une prop (`closeLabel` de `DialogContent`, `containerLabel` et `closeLabel` de `Toaster`, par exemple), traduit par l'app.

**`AppearanceMenu`**, le choix du mode : un bouton icône, qui montre le mode courant et ouvre un menu clair, sombre ou système. Il appelle `useAppearance` lui-même ; `theme` est le thème de l'app :

```tsx
<AppearanceMenu
  theme="tech"
  label={t('appearance.label')}
  lightLabel={t('appearance.light')}
  darkLabel={t('appearance.dark')}
  systemLabel={t('appearance.system')}
/>;
```

**`FeedbackButton`**, le bouton de signalement (cadrage §10) : sans `onReport`, il reste indisponible, et `unavailableReason` explique pourquoi, au survol, au focus, au clic ou au toucher, et aux lecteurs d'écran. Il ne soumet jamais un formulaire. Le service `feedback` lui donnera son `onReport`.

**`Form`**, les formulaires sur react-hook-form. C'est une dépendance pair du paquet, comme React : toute app qui importe `@marblestudio/ui` l'installe, et ajoute zod et `@hookform/resolvers` pour valider par un schéma.

`Form` reçoit le résultat de `useForm`, puis chaque champ est un `FormField` qui contient `FormItem`, `FormLabel`, `FormControl` (autour du champ), `FormDescription` et `FormMessage`. Le libellé, l'aide et l'erreur sont reliés au champ (`aria-describedby`, `aria-invalid`), et le message d'erreur est celui du schéma, traduit par l'app. `FormLabel` nomme aussi le champ par `aria-labelledby`, ce qui nomme un `RadioGroup`, qu'un `<label>` ne peut pas nommer :

```tsx
const form = useForm({ resolver: zodResolver(schema), defaultValues: { name: '' } });

<Form {...form}>
  <form onSubmit={form.handleSubmit(save)}>
    <FormField
      control={form.control}
      name="name"
      render={({ field }) => (
        <FormItem>
          <FormLabel>{t('name')}</FormLabel>
          <FormControl>
            <Input {...field} />
          </FormControl>
          <FormMessage />
        </FormItem>
      )}
    />
  </form>
</Form>;
```

## Utilitaire

`cn(...)` assemble des classes Tailwind, et la dernière l'emporte en cas de conflit.
