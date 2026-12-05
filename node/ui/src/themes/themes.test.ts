// @vitest-environment node
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { contrastRatio, minTextContrast, readThemeVariables, textPairs } from './themeTools.js';

const src = new URL('../', import.meta.url);
const read = (path: string): string => readFileSync(new URL(path, src), 'utf8');

/** Variables the base stylesheet maps to Tailwind colors: every theme must define them. */
const expected = [
  ...new Set(
    [...read('styles.css').matchAll(/var\(--([a-z0-9-]+)\)/g)]
      .map((m) => m[1] ?? '')
      .filter((name) => name !== 'radius'),
  ),
].sort();

describe.each(['tech', 'app', 'spare'])('%s theme', (theme) => {
  const css = read(`themes/${theme}.css`);

  describe.each([
    ['light', [...expected, 'radius'].sort()],
    ['dark', expected],
  ] as const)('%s', (mode, names) => {
    const vars = readThemeVariables(css, mode);

    it('defines every expected variable', () => {
      expect([...vars.keys()].sort()).toEqual(names);
    });

    it('uses oklch for every color', () => {
      const colors = [...vars].filter(([name]) => name !== 'radius').map(([, value]) => value);
      expect(colors.every((value) => value.startsWith('oklch('))).toBe(true);
    });

    it.each(textPairs)(`keeps %s on %s at ${minTextContrast}:1 or more`, (fg, bg) => {
      expect(contrastRatio(vars.get(fg) ?? '', vars.get(bg) ?? '')).toBeGreaterThanOrEqual(
        minTextContrast,
      );
    });
  });
});
