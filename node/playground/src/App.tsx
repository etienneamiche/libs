import { Toaster, TooltipProvider } from '@marblestudio/ui';
import type { ThemeMode } from '@marblestudio/ui/theme-tools';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ThemeEditor } from './editor/ThemeEditor';
import { sourceThemes, type ThemeName } from './editor/themes';
import { Gallery } from './gallery/Gallery';
import { Toolbar } from './Toolbar';

export function App() {
  const { t } = useTranslation();
  const [theme, setTheme] = useState<ThemeName>('tech');
  const [mode, setMode] = useState<ThemeMode>('light');
  // Each theme keeps its edits while another one is on screen.
  const [sheets, setSheets] = useState<Record<ThemeName, string>>({ ...sourceThemes });
  const css = sheets[theme];
  const setCss = (next: string) => setSheets((current) => ({ ...current, [theme]: next }));

  // On <html>, like in an app, so menus and dialogs rendered in portals follow the mode too.
  useEffect(() => {
    document.documentElement.classList.toggle('dark', mode === 'dark');
  }, [mode]);

  return (
    <TooltipProvider>
      <title>{t('title')}</title>
      <style>{css}</style>
      <div className="flex h-screen flex-col">
        <Toolbar
          theme={theme}
          onThemeChange={setTheme}
          mode={mode}
          onModeChange={setMode}
          css={css}
          modified={css !== sourceThemes[theme]}
          onReset={() => setCss(sourceThemes[theme])}
        />
        <div className="flex min-h-0 flex-1">
          <main className="flex-1 overflow-y-auto p-6">
            <Gallery />
          </main>
          <aside
            aria-label={t('editor.title')}
            className="w-96 shrink-0 overflow-y-auto border-l p-4"
          >
            <ThemeEditor css={css} mode={mode} onChange={setCss} />
          </aside>
        </div>
      </div>
      <Toaster containerLabel={t('toaster.label')} closeLabel={t('toaster.close')} closeButton />
    </TooltipProvider>
  );
}
