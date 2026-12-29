// @vitest-environment node
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { themeCatalog, themeNames } from './catalog.js';
import {
  contrastRatio,
  edgePairs,
  minEdgeContrast,
  minTextContrast,
  readVariables,
  resolveVariables,
  textPairs,
} from './themeTools.js';

const src = new URL('../', import.meta.url);
const read = (path: string): string => readFileSync(new URL(path, src), 'utf8');

/** The stylesheets of each theme, in the order its entry file imports them. */
const sources: Record<string, string[]> = {
  tech: ['themes/tech/design.css', 'themes/tech/palettes.css'],
  app: ['themes/app/design.css', 'themes/app/palettes.css'],
  spare: ['themes/spare/palettes.css'],
};

/** Text pairs drawn by one theme's own design only. */
const themeTextPairs: Record<string, [string, string][]> = {
  // An invalid field with focus takes the alert fill: its value and placeholder sit on it.
  tech: [
    ['destructive', 'tech-alert-soft'],
    ['foreground', 'tech-alert-soft'],
    ['muted-foreground', 'tech-alert-soft'],
  ],
  app: [['destructive', 'app-danger-soft']],
};

/** Variables the base stylesheet maps to Tailwind colors: every theme must define them. */
const expected = [
  ...new Set(
    [...read('styles.css').matchAll(/var\(--([a-z0-9-]+)\)/g)]
      .map((m) => m[1] ?? '')
      .filter((name) => name !== 'radius'),
  ),
].sort();

/** The scroll bar thumb of the base stylesheet; its track is transparent, over any of the surfaces. */
const thumb =
  /scrollbar-color: var\(--([a-z-]+)\) transparent;/.exec(read('styles.css'))?.[1] ?? '';
const surfaces = ['background', 'card', 'popover', 'muted', 'secondary', 'accent', 'sidebar'];

/** What the browser sees for a theme, a palette (or none: the default) and a mode. */
function resolved(css: string, theme: string, palette: string | undefined, dark: boolean) {
  const root = `:root[data-theme="${theme}"]`;
  const selectors = [root, ...(dark ? [`${root}.dark`] : [])];
  if (palette !== undefined) {
    selectors.push(`${root}[data-palette="${palette}"]`);
    if (dark) selectors.push(`${root}[data-palette="${palette}"].dark`);
  }
  const merged = new Map<string, string>();
  for (const selector of selectors) {
    for (const [name, value] of readVariables(css, selector)) merged.set(name, value);
  }
  return resolveVariables(merged);
}

it('gives the browser the mode of the page', () => {
  const css = read('styles.css');
  expect(css).toMatch(/:root \{[^}]*color-scheme: light;/);
  expect(css).toMatch(/:root\.dark \{[^}]*color-scheme: dark;/);
});

describe.each(themeNames)('%s theme', (theme) => {
  const css = (sources[theme] ?? []).map(read).join('\n');
  const palettes = [undefined, ...themeCatalog[theme].palettes];

  const cases = palettes.flatMap((palette) =>
    [false, true].map((dark) => ({
      label: `${palette ?? '(default)'}${dark ? ', dark' : ''}`,
      palette,
      dark,
    })),
  );

  describe.each(cases)('palette $label', ({ palette, dark }) => {
    const vars = resolved(css, theme, palette, dark);

    it('defines every expected variable in oklch', () => {
      for (const name of expected) {
        expect(vars.get(name), name).toMatch(/^oklch\(/);
      }
    });

    it.each(textPairs)(`keeps %s on %s at ${minTextContrast}:1 or more`, (fg, bg) => {
      expect(contrastRatio(vars.get(fg) ?? '', vars.get(bg) ?? '')).toBeGreaterThanOrEqual(
        minTextContrast,
      );
    });

    it.each(edgePairs)(`keeps %s on %s at ${minEdgeContrast}:1 or more`, (edge, bg) => {
      expect(contrastRatio(vars.get(edge) ?? '', vars.get(bg) ?? '')).toBeGreaterThanOrEqual(
        minEdgeContrast,
      );
    });

    it.each(surfaces)(`keeps the scroll bar on %s at ${minEdgeContrast}:1 or more`, (surface) => {
      expect(contrastRatio(vars.get(thumb) ?? '', vars.get(surface) ?? '')).toBeGreaterThanOrEqual(
        minEdgeContrast,
      );
    });

    const ownPairs = themeTextPairs[theme] ?? [];
    it.runIf(ownPairs.length > 0).each(ownPairs)(
      `keeps its own %s on %s at ${minTextContrast}:1 or more`,
      (fg, bg) => {
        expect(contrastRatio(vars.get(fg) ?? '', vars.get(bg) ?? '')).toBeGreaterThanOrEqual(
          minTextContrast,
        );
      },
    );
  });
});
