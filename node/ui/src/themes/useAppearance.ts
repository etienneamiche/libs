import { useLayoutEffect, useSyncExternalStore } from 'react';
import { defaultPalette, isPalette, type PaletteName, type ThemeName } from './catalog.js';

/** `system` follows the operating system's light or dark setting. */
export type AppearanceMode = 'light' | 'dark' | 'system';

const modes: readonly AppearanceMode[] = ['light', 'dark', 'system'];

type Appearance<T extends ThemeName> = { palette: PaletteName<T>; mode: AppearanceMode };

const storageKey = (theme: ThemeName): string => `marblestudio.appearance.${theme}`;

/** Every mounted hook, so that a change made by one reaches the others. */
const subscribers = new Set<() => void>();

/** Choices the browser refused to save (storage full or blocked), by storage key. */
const unsaved = new Map<string, string>();

/** The saved text itself: a string, so the snapshot is stable between two changes. */
function read(theme: ThemeName): string | null {
  const key = storageKey(theme);
  try {
    return unsaved.get(key) ?? localStorage.getItem(key);
  } catch {
    return null;
  }
}

/** The choice in a saved text, or the theme's default palette and the system mode. */
function parse<T extends ThemeName>(theme: T, text: string | null): Appearance<T> {
  let saved: { palette?: unknown; mode?: unknown } = {};
  try {
    saved = JSON.parse(text ?? '{}') ?? {};
  } catch {
    // Unreadable text: start from the defaults.
  }
  return {
    palette: isPalette(theme, saved.palette) ? saved.palette : defaultPalette(theme),
    mode: modes.includes(saved.mode as AppearanceMode) ? (saved.mode as AppearanceMode) : 'system',
  };
}

function save(theme: ThemeName, appearance: Appearance<ThemeName>): void {
  const key = storageKey(theme);
  const text = JSON.stringify(appearance);
  try {
    localStorage.setItem(key, text);
    unsaved.delete(key);
  } catch {
    // Storage full or blocked: the choice lasts until the page closes.
    unsaved.set(key, text);
  }
  for (const notify of subscribers) notify();
}

function subscribeToChoices(onChange: () => void): () => void {
  // The browser sends `storage` to the other tabs only.
  const onStorage = (event: StorageEvent) => {
    // The other tab's choice is newer than the one kept in memory here.
    if (event.key !== null) unsaved.delete(event.key);
    onChange();
  };
  subscribers.add(onChange);
  window.addEventListener('storage', onStorage);
  return () => {
    subscribers.delete(onChange);
    window.removeEventListener('storage', onStorage);
  };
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
 * and kept in the browser, per theme. Every call in the page shares the same choice: call it
 * wherever it is needed, with the app's theme.
 */
export function useAppearance<T extends ThemeName>(theme: T) {
  const saved = useSyncExternalStore(
    subscribeToChoices,
    () => read(theme),
    () => null,
  );
  const { palette, mode } = parse(theme, saved);

  const systemDark = useSyncExternalStore(subscribeToSystem, systemIsDark, () => false);
  const dark = mode === 'dark' || (mode === 'system' && systemDark);

  // Before the browser paints, so the first display is already in the right mode.
  useLayoutEffect(() => {
    const root = document.documentElement;
    root.dataset.theme = theme;
    root.dataset.palette = palette;
    root.classList.toggle('dark', dark);
  }, [theme, palette, dark]);

  // From the latest choice, so two changes in the same event both apply.
  const update = (change: Partial<Appearance<T>>) =>
    save(theme, { ...parse(theme, read(theme)), ...change });

  return {
    palette,
    setPalette: (next: PaletteName<T>) => update({ palette: next }),
    mode,
    setMode: (next: AppearanceMode) => update({ mode: next }),
    /** Whether dark mode is on, after resolving `system`. */
    dark,
  };
}
