// @vitest-environment node
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const src = new URL('../', import.meta.url);
const read = (path: string): string => readFileSync(new URL(path, src), 'utf8');

/** Body of the first `<selector> { … }` block of the stylesheet. */
function block(css: string, selector: string): string {
  const start = css.indexOf(`${selector} {`);
  return start === -1 ? '' : css.slice(start, css.indexOf('}', start));
}

/** Variables declared in a block, with their raw values. */
function variables(css: string, selector: string): Map<string, string> {
  const found = block(css, selector).matchAll(/^\s*--([a-z0-9-]+):\s*([^;]+);/gm);
  return new Map([...found].map((m) => [m[1] ?? '', m[2] ?? '']));
}

/** Variables the base stylesheet maps to Tailwind colors: every theme must define them. */
const expected = [
  ...new Set(
    [...read('styles.css').matchAll(/var\(--([a-z0-9-]+)\)/g)]
      .map((m) => m[1] ?? '')
      .filter((name) => name !== 'radius'),
  ),
].sort();

/** WCAG relative luminance of an opaque `oklch(L C H)` color, clipped to sRGB. */
function luminance(value: string): number {
  const match = /^oklch\(([\d.]+) ([\d.]+) ([\d.]+)\)$/.exec(value);
  if (!match) throw new Error(`not an opaque oklch color: ${value}`);
  const [l, c, h] = match.slice(1).map(Number) as [number, number, number];
  const a = c * Math.cos((h * Math.PI) / 180);
  const b = c * Math.sin((h * Math.PI) / 180);
  const lms = [
    (l + 0.3963377774 * a + 0.2158037573 * b) ** 3,
    (l - 0.1055613458 * a - 0.0638541728 * b) ** 3,
    (l - 0.0894841775 * a - 1.291485548 * b) ** 3,
  ] as const;
  const clip = (x: number): number => Math.min(1, Math.max(0, x));
  const r = clip(4.0767416621 * lms[0] - 3.3077115913 * lms[1] + 0.2309699292 * lms[2]);
  const g = clip(-1.2684380046 * lms[0] + 2.6097574011 * lms[1] - 0.3413193965 * lms[2]);
  const bl = clip(-0.0041960863 * lms[0] - 0.7034186147 * lms[1] + 1.707614701 * lms[2]);
  return 0.2126 * r + 0.7152 * g + 0.0722 * bl;
}

function contrast(fg: string, bg: string): number {
  const [hi, lo] = [luminance(fg), luminance(bg)].sort((x, y) => y - x) as [number, number];
  return (hi + 0.05) / (lo + 0.05);
}

/** Text and the backgrounds it is drawn on, colored text included: WCAG AA asks for 4.5:1 on normal text. */
const textPairs = [
  ['foreground', 'background'],
  ['card-foreground', 'card'],
  ['popover-foreground', 'popover'],
  ['primary-foreground', 'primary'],
  ['secondary-foreground', 'secondary'],
  ['muted-foreground', 'muted'],
  ['muted-foreground', 'background'],
  ['muted-foreground', 'card'],
  ['muted-foreground', 'popover'],
  ['primary', 'background'],
  ['destructive', 'background'],
  ['destructive', 'card'],
  ['muted-foreground', 'accent'],
  ['background', 'foreground'],
  ['destructive', 'popover'],
  ['accent-foreground', 'accent'],
  ['destructive-foreground', 'destructive'],
  ['sidebar-foreground', 'sidebar'],
  ['sidebar-primary-foreground', 'sidebar-primary'],
  ['sidebar-accent-foreground', 'sidebar-accent'],
] as const;

describe.each(['tech', 'app', 'spare'])('%s theme', (theme) => {
  const css = read(`themes/${theme}.css`);

  describe.each([
    [':root', 'light', [...expected, 'radius'].sort()],
    ['.dark', 'dark', expected],
  ])('%s (%s)', (selector, _mode, names) => {
    const vars = variables(css, selector);

    it('defines every expected variable', () => {
      expect([...vars.keys()].sort()).toEqual(names);
    });

    it('uses oklch for every color', () => {
      const colors = [...vars].filter(([name]) => name !== 'radius').map(([, value]) => value);
      expect(colors.every((value) => value.startsWith('oklch('))).toBe(true);
    });

    it.each(textPairs)('keeps %s on %s at 4.5:1 or more', (fg, bg) => {
      expect(contrast(vars.get(fg) ?? '', vars.get(bg) ?? '')).toBeGreaterThanOrEqual(4.5);
    });
  });
});
