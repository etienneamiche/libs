import { type ThemeName, Toaster, TooltipProvider, useAppearance } from '@marblestudio/ui';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Gallery } from './gallery/Gallery';
import { Toolbar } from './Toolbar';

export function App() {
  const { t } = useTranslation();
  const [theme, setTheme] = useState<ThemeName>('tech');
  const { palette, setPalette, mode, setMode } = useAppearance(theme);

  return (
    <TooltipProvider>
      <title>{t('title')}</title>
      <Toolbar
        theme={theme}
        onThemeChange={setTheme}
        palette={palette}
        onPaletteChange={setPalette}
        mode={mode}
        onModeChange={setMode}
      />
      <main className="mx-auto w-full max-w-5xl p-6">
        <Gallery theme={theme} />
      </main>
      <Toaster containerLabel={t('toaster.label')} closeLabel={t('toaster.close')} closeButton />
    </TooltipProvider>
  );
}
