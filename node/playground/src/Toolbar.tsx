import { Badge, Button, toast } from '@marblestudio/ui';
import type { ThemeMode } from '@marblestudio/ui/theme-tools';
import { CopyIcon, DownloadIcon, MoonIcon, RotateCcwIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { downloadTheme, type ThemeName, themeNames } from './editor/themes';

type ToolbarProps = {
  theme: ThemeName;
  onThemeChange: (theme: ThemeName) => void;
  mode: ThemeMode;
  onModeChange: (mode: ThemeMode) => void;
  /** The theme stylesheet, with its edits. */
  css: string;
  modified: boolean;
  onReset: () => void;
};

export function Toolbar({
  theme,
  onThemeChange,
  mode,
  onModeChange,
  css,
  modified,
  onReset,
}: ToolbarProps) {
  const { t } = useTranslation();
  const copy = async () => {
    try {
      await navigator.clipboard.writeText(css);
      toast.success(t('toolbar.copied', { theme }));
    } catch {
      toast.error(t('toolbar.copyFailed'));
    }
  };

  return (
    <header className="flex flex-wrap items-center gap-3 border-b px-6 py-3">
      <h1 className="mr-auto font-semibold text-lg">{t('title')}</h1>
      <fieldset className="flex items-center gap-1">
        <legend className="sr-only">{t('toolbar.themes')}</legend>
        {themeNames.map((name) => (
          <Button
            key={name}
            size="sm"
            variant={name === theme ? 'default' : 'outline'}
            aria-pressed={name === theme}
            onClick={() => onThemeChange(name)}
          >
            {name}
          </Button>
        ))}
      </fieldset>
      <Button
        size="sm"
        variant="outline"
        aria-pressed={mode === 'dark'}
        onClick={() => onModeChange(mode === 'dark' ? 'light' : 'dark')}
      >
        <MoonIcon aria-hidden="true" />
        {t('toolbar.dark')}
      </Button>
      {modified && <Badge variant="outline">{t('toolbar.modified')}</Badge>}
      <Button size="sm" variant="secondary" onClick={copy}>
        <CopyIcon aria-hidden="true" />
        {t('toolbar.copy')}
      </Button>
      <Button size="sm" variant="secondary" onClick={() => downloadTheme(theme, css)}>
        <DownloadIcon aria-hidden="true" />
        {t('toolbar.download')}
      </Button>
      <Button size="sm" variant="ghost" disabled={!modified} onClick={onReset}>
        <RotateCcwIcon aria-hidden="true" />
        {t('toolbar.reset')}
      </Button>
    </header>
  );
}
