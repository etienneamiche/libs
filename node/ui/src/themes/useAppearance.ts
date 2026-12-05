import { useEffect, useState, useSyncExternalStore } from 'react';
import { defaultPalette, isPalette, type PaletteName, type ThemeName } from './catalog.js';

/** `system` follows the operating system's light or dark setting. */
export type AppearanceMode = 'light' | 'dark' | 'system';

const modes: readonly AppearanceMode[] = ['light', 'dark', 'system'];

type Appearance<T extends ThemeName> = { theme: T; palette: PaletteName<T>; mode: AppearanceMode };

const storageKey = (theme: ThemeName): string => `marblestudio.appearance.${theme}`;

/** The choice saved for a theme, or its default palette and the system mode. */
function load<T extends ThemeName>(theme: T): Appearance<T> {
  let saved: { palette?: unknown; mode?: unknown } = {};
  try {
    saved = JSON.parse(localStorage.getItem(storageKey(theme)) ?? '{}') ?? {};
  } catch {
    // Unreadable or blocked storage: start from the defaults.
  }
  return {
    theme,
    palette: isPalette(theme, saved.palette) ? saved.palette : defaultPalette(theme),
    mode: modes.includes(saved.mode as AppearanceMode) ? (saved.mode as AppearanceMode) : 'system',
  };
}

function save(appearance: Appearance<ThemeName>): void {
  try {
    localStorage.setItem(
      storageKey(appearance.theme),
      JSON.stringify({ palette: appearance.palette, mode: appearance.mode }),
    );
  } catch {
    // Storage full or blocked: the choice lasts until the page closes.
  }
}

const darkQuery = '(prefers-color-scheme: dark)';

function subscribeToSystem(onChange: () => void): () => void {
  if (typeof window.matchMedia !== 'function') return () => {};
  const query = window.matchMedia(darkQuery);
  query.addEventListener('change', onChange);
  return () => query.removeEventListener('change', onChange);
}

const systemIsDark = (): boolean =>
  typeof window.matchMedia === 'function' && window.matchMedia(darkQuery).matches;

/**
 * The palette and mode of the app, applied to <html> (`data-theme`, `data-palette`, `dark` class)
 * and kept in the browser, per theme. Call it once, near the root of the app.
 */
export function useAppearance<T extends ThemeName>(theme: T) {
  const [appearance, setAppearance] = useState<Appearance<ThemeName>>(() => load(theme));
  const current = appearance.theme === theme ? (appearance as Appearance<T>) : load(theme);
  if (current !== appearance) setAppearance(current);

  const systemDark = useSyncExternalStore(subscribeToSystem, systemIsDark, () => false);
  const dark = current.mode === 'dark' || (current.mode === 'system' && systemDark);

  useEffect(() => {
    const root = document.documentElement;
    root.dataset.theme = current.theme;
    root.dataset.palette = current.palette;
    root.classList.toggle('dark', dark);
  }, [current.theme, current.palette, dark]);

  // From the latest state, so two changes in the same event both apply.
  const update = (change: Partial<Pick<Appearance<T>, 'palette' | 'mode'>>) =>
    setAppearance((previous) => {
      const next = { ...(previous.theme === theme ? previous : load(theme)), ...change };
      save(next);
      return next;
    });

  return {
    palette: current.palette,
    setPalette: (palette: PaletteName<T>) => update({ palette }),
    mode: current.mode,
    setMode: (mode: AppearanceMode) => update({ mode }),
    /** Whether dark mode is on, after resolving `system`. */
    dark,
  };
}
