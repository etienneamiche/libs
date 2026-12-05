import {
  type AppearanceMode,
  Button,
  type PaletteName,
  type ThemeName,
  themeCatalog,
  themeNames,
} from '@marblestudio/ui';
import { useTranslation } from 'react-i18next';

const modes: readonly AppearanceMode[] = ['light', 'dark', 'system'];

type ToolbarProps = {
  theme: ThemeName;
  onThemeChange: (theme: ThemeName) => void;
  palette: PaletteName;
  onPaletteChange: (palette: PaletteName) => void;
  mode: AppearanceMode;
  onModeChange: (mode: AppearanceMode) => void;
};

/** A row of toggle buttons, one of them pressed. */
function Choice<T extends string>({
  legend,
  values,
  value,
  label,
  onChange,
}: {
  legend: string;
  values: readonly T[];
  value: T;
  label: (value: T) => string;
  onChange: (value: T) => void;
}) {
  return (
    <fieldset className="flex flex-wrap items-center gap-1">
      <legend className="sr-only">{legend}</legend>
      {values.map((item) => (
        <Button
          key={item}
          size="sm"
          variant={item === value ? 'default' : 'ghost'}
          aria-pressed={item === value}
          onClick={() => onChange(item)}
        >
          {label(item)}
        </Button>
      ))}
    </fieldset>
  );
}

export function Toolbar({
  theme,
  onThemeChange,
  palette,
  onPaletteChange,
  mode,
  onModeChange,
}: ToolbarProps) {
  const { t } = useTranslation();

  return (
    <header className="top-0 z-10 md:sticky flex flex-wrap items-center gap-x-6 gap-y-2 border-b bg-background px-6 py-3">
      <h1 className="mr-auto font-semibold text-lg">{t('title')}</h1>
      <Choice
        legend={t('toolbar.themes')}
        values={themeNames}
        value={theme}
        label={(item) => t(`toolbar.theme.${item}`)}
        onChange={onThemeChange}
      />
      <Choice<PaletteName>
        legend={t('toolbar.palettes')}
        values={themeCatalog[theme].palettes}
        value={palette}
        label={(item) => t(`toolbar.palette.${item}`)}
        onChange={onPaletteChange}
      />
      <Choice
        legend={t('toolbar.modes')}
        values={modes}
        value={mode}
        label={(item) => t(`toolbar.mode.${item}`)}
        onChange={onModeChange}
      />
    </header>
  );
}
