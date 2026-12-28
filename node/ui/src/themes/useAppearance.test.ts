import { act, renderHook } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useAppearance } from './useAppearance.js';

const root = document.documentElement;

describe('useAppearance', () => {
  afterEach(() => {
    localStorage.clear();
    root.removeAttribute('data-theme');
    root.removeAttribute('data-palette');
    root.classList.remove('dark');
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it('starts on the default palette and the system mode', () => {
    const { result } = renderHook(() => useAppearance('tech'));
    expect(result.current.palette).toBe('aero');
    expect(result.current.mode).toBe('system');
    expect(root.dataset.theme).toBe('tech');
    expect(root.dataset.palette).toBe('aero');
    // jsdom has no matchMedia: the system counts as light.
    expect(root).not.toHaveClass('dark');
  });

  it('applies and keeps the chosen palette and mode', () => {
    const { result, unmount } = renderHook(() => useAppearance('tech'));
    act(() => result.current.setPalette('rally'));
    act(() => result.current.setMode('dark'));
    expect(root.dataset.palette).toBe('rally');
    expect(root).toHaveClass('dark');
    unmount();

    const again = renderHook(() => useAppearance('tech'));
    expect(again.result.current.palette).toBe('rally');
    expect(again.result.current.mode).toBe('dark');
  });

  it('follows the system setting in system mode', () => {
    const listeners = new Set<() => void>();
    const query = {
      matches: false,
      addEventListener: (_: string, listener: () => void) => listeners.add(listener),
      removeEventListener: (_: string, listener: () => void) => listeners.delete(listener),
    };
    vi.stubGlobal('matchMedia', () => query);

    const { result } = renderHook(() => useAppearance('tech'));
    expect(root).not.toHaveClass('dark');

    act(() => {
      query.matches = true;
      for (const listener of listeners) listener();
    });
    expect(result.current.dark).toBe(true);
    expect(root).toHaveClass('dark');

    act(() => result.current.setMode('light'));
    expect(root).not.toHaveClass('dark');
  });

  it('applies two changes made in the same event', () => {
    const { result } = renderHook(() => useAppearance('tech'));
    act(() => {
      result.current.setPalette('braun');
      result.current.setMode('dark');
    });
    expect(result.current.palette).toBe('braun');
    expect(result.current.mode).toBe('dark');
    expect(JSON.parse(localStorage.getItem('marblestudio.appearance.tech') ?? '{}')).toEqual({
      palette: 'braun',
      mode: 'dark',
    });
  });

  it('keeps one choice per theme', () => {
    const { result, rerender } = renderHook(({ theme }) => useAppearance(theme), {
      initialProps: { theme: 'tech' as 'tech' | 'app' },
    });
    act(() => result.current.setPalette('acid'));
    rerender({ theme: 'app' });
    expect(result.current.palette).toBe('ink');
    expect(root.dataset.theme).toBe('app');
    rerender({ theme: 'tech' });
    expect(result.current.palette).toBe('acid');
  });

  it('ignores a saved palette the theme does not have', () => {
    localStorage.setItem('marblestudio.appearance.tech', '{"palette":"neon","mode":"sepia"}');
    const { result } = renderHook(() => useAppearance('tech'));
    expect(result.current.palette).toBe('aero');
    expect(result.current.mode).toBe('system');
  });

  it('shares one choice between every call in the page', () => {
    const first = renderHook(() => useAppearance('tech'));
    const second = renderHook(() => useAppearance('tech'));
    act(() => first.result.current.setMode('dark'));
    act(() => second.result.current.setPalette('rally'));
    for (const { result } of [first, second]) {
      expect(result.current.mode).toBe('dark');
      expect(result.current.palette).toBe('rally');
    }
  });

  it('follows a change made in another tab', () => {
    const { result } = renderHook(() => useAppearance('tech'));
    const key = 'marblestudio.appearance.tech';
    act(() => {
      localStorage.setItem(key, '{"palette":"rally","mode":"dark"}');
      window.dispatchEvent(new StorageEvent('storage', { key }));
    });
    expect(result.current.palette).toBe('rally');
    expect(root).toHaveClass('dark');
  });

  it('keeps the choice until the page closes when the storage is blocked', () => {
    const blocked = () => {
      throw new DOMException('Blocked', 'SecurityError');
    };
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(blocked);
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(blocked);
    const first = renderHook(() => useAppearance('tech'));
    act(() => first.result.current.setMode('dark'));
    expect(root).toHaveClass('dark');
    first.unmount();

    const { result, rerender } = renderHook(() => useAppearance('tech'));
    expect(result.current.mode).toBe('dark');

    // Once a choice is saved again, nothing is left in memory.
    vi.restoreAllMocks();
    act(() => result.current.setMode('light'));
    expect(result.current.mode).toBe('light');
    localStorage.clear();
    rerender();
    expect(result.current.mode).toBe('system');
  });
});
