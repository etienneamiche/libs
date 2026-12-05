// @vitest-environment node
import { describe, expect, it } from 'vitest';
import {
  addToCatalog,
  importShadcnTheme,
  paletteCss,
  paletteVariables,
  parseColor,
  toOklch,
  upsertPalette,
} from './shadcnTheme.js';
import {
  contrastRatio,
  edgePairs,
  minEdgeContrast,
  minTextContrast,
  readVariables,
  textPairs,
} from './themeTools.js';

/** The neutral theme of shadcn/ui v4, as its docs give it: no destructive text color, a
    translucent dark input, and a muted text under 4.5:1 on the muted background. */
const shadcnNeutral = `
:root {
  --radius: 0.625rem;
  --background: oklch(1 0 0);
  --foreground: oklch(0.145 0 0);
  --card: oklch(1 0 0);
  --card-foreground: oklch(0.145 0 0);
  --popover: oklch(1 0 0);
  --popover-foreground: oklch(0.145 0 0);
  --primary: oklch(0.205 0 0);
  --primary-foreground: oklch(0.985 0 0);
  --secondary: oklch(0.97 0 0);
  --secondary-foreground: oklch(0.205 0 0);
  --muted: oklch(0.97 0 0);
  --muted-foreground: oklch(0.556 0 0);
  --accent: oklch(0.97 0 0);
  --accent-foreground: oklch(0.205 0 0);
  --destructive: oklch(0.577 0.245 27.325);
  --border: oklch(0.922 0 0);
  --input: oklch(0.922 0 0);
  --ring: oklch(0.708 0 0);
}

.dark {
  --background: oklch(0.145 0 0);
  --foreground: oklch(0.985 0 0);
  --card: oklch(0.205 0 0);
  --card-foreground: oklch(0.985 0 0);
  --popover: oklch(0.205 0 0);
  --popover-foreground: oklch(0.985 0 0);
  --primary: oklch(0.922 0 0);
  --primary-foreground: oklch(0.205 0 0);
  --secondary: oklch(0.269 0 0);
  --secondary-foreground: oklch(0.985 0 0);
  --muted: oklch(0.269 0 0);
  --muted-foreground: oklch(0.708 0 0);
  --accent: oklch(0.269 0 0);
  --accent-foreground: oklch(0.985 0 0);
  --destructive: oklch(0.704 0.191 22.216);
  --border: oklch(1 0 0 / 10%);
  --input: oklch(1 0 0 / 15%);
  --ring: oklch(0.556 0 0);
}

@theme inline {
  --color-background: var(--background);
}
`;

/** The same kind of theme in shadcn v3: bare HSL triples, plus a font and a shadow. */
const shadcnV3 = `
:root {
  --font-sans: Geist, sans-serif;
  --shadow-sm: 0 1px 2px rgb(0 0 0 / 5%);
  --background: 0 0% 100%;
  --foreground: 222.2 84% 4.9%;
  --primary: 221.2 83.2% 53.3%;
  --primary-foreground: 210 40% 98%;
  --secondary: 210 40% 96.1%;
  --secondary-foreground: 222.2 47.4% 11.2%;
  --muted: 210 40% 96.1%;
  --muted-foreground: 215.4 16.3% 46.9%;
  --accent: 210 40% 96.1%;
  --accent-foreground: 222.2 47.4% 11.2%;
  --destructive: 0 84.2% 60.2%;
  --destructive-foreground: 210 40% 98%;
  --border: 214.3 31.8% 91.4%;
  --input: 214.3 31.8% 91.4%;
}
.dark {
  --background: 222.2 84% 4.9%;
  --foreground: 210 40% 98%;
  --primary: 217.2 91.2% 59.8%;
  --primary-foreground: 222.2 47.4% 11.2%;
  --secondary: 217.2 32.6% 17.5%;
  --secondary-foreground: 210 40% 98%;
  --muted: 217.2 32.6% 17.5%;
  --muted-foreground: 215 20.2% 65.1%;
  --accent: 217.2 32.6% 17.5%;
  --accent-foreground: 210 40% 98%;
  --destructive: 0 62.8% 30.6%;
  --destructive-foreground: 210 40% 98%;
  --border: 217.2 32.6% 17.5%;
  --input: 217.2 32.6% 17.5%;
}
`;

describe('toOklch', () => {
  it.each([
    ['#ffffff', 'oklch(1 0 0)'],
    ['#000', 'oklch(0 0 0)'],
    ['hsl(0 0% 100%)', 'oklch(1 0 0)'],
    ['hsl(0, 0%, 0%)', 'oklch(0 0 0)'],
    ['0 0% 100%', 'oklch(1 0 0)'],
    ['rgb(255 0 0)', 'oklch(0.628 0.258 29.2)'],
    ['rgba(255, 0, 0, 0.5)', 'oklch(0.628 0.258 29.2 / 0.5)'],
    ['#ff000080', 'oklch(0.628 0.258 29.2 / 0.502)'],
    ['oklch(62.8% 0.258 29.2)', 'oklch(0.628 0.258 29.2)'],
    ['oklch(1 0 0 / 15%)', 'oklch(1 0 0 / 0.15)'],
    ['oklch(0.628 64.5% 29.2)', 'oklch(0.628 0.258 29.2)'],
    ['oklch(0.628 0.258 -330.8)', 'oklch(0.628 0.258 29.2)'],
    ['oklch(0.628 0.258 0.0811turn)', 'oklch(0.628 0.258 29.2)'],
    ['oklch(0.7 none none)', 'oklch(0.7 0 0)'],
    ['hsl(-360deg 100% 50%)', 'oklch(0.628 0.258 29.2)'],
    ['hsl(0 100 50)', 'oklch(0.628 0.258 29.2)'],
  ])('reads %s as %s', (input, expected) => {
    expect(toOklch(input)).toBe(expected);
  });

  it('refuses what is not a color', () => {
    expect(toOklch('var(--primary)')).toBeUndefined();
    expect(toOklch('0.625rem')).toBeUndefined();
    expect(toOklch('oklch(0.5 abc 20)')).toBeUndefined();
    expect(toOklch('hsl(red 100% 50%)')).toBeUndefined();
    expect(toOklch('oklch(0.5 0.1 20px)')).toBeUndefined();
  });
});

describe('importShadcnTheme', () => {
  describe.each([
    ['shadcn v4', shadcnNeutral],
    ['shadcn v3', shadcnV3],
  ])('from %s', (_, css) => {
    const imported = importShadcnTheme(css);

    it.each(['light', 'dark'] as const)('sets every palette variable in oklch (%s)', (mode) => {
      for (const name of paletteVariables) {
        expect(imported[mode].get(name), name).toMatch(/^oklch\(/);
      }
    });

    it.each(['light', 'dark'] as const)('meets the contrasts of the theme test (%s)', (mode) => {
      const vars = imported[mode];
      for (const [fg, bg] of textPairs) {
        expect(
          contrastRatio(vars.get(fg) ?? '', vars.get(bg) ?? ''),
          `${fg} on ${bg}`,
        ).toBeGreaterThanOrEqual(minTextContrast);
      }
      for (const [edge, bg] of edgePairs) {
        expect(
          contrastRatio(vars.get(edge) ?? '', vars.get(bg) ?? ''),
          `${edge} on ${bg}`,
        ).toBeGreaterThanOrEqual(minEdgeContrast);
      }
    });
  });

  it('says what it derived, fixed and left out', () => {
    const { light, dark, notes } = importShadcnTheme(shadcnNeutral);
    expect(light.get('radius')).toBe('0.625rem');
    expect(dark.has('radius')).toBe(false);
    expect(notes).toContain('light: --destructive-foreground derived from --destructive.');
    expect(notes.some((note) => note.startsWith('dark: --input set to'))).toBe(true);
    expect(notes.some((note) => note.startsWith('light: --muted-foreground set to'))).toBe(true);
    expect(notes.join('\n')).not.toContain('stays at');
  });

  it('keeps fonts and names those to load, and lists what it ignores', () => {
    const { light, notes } = importShadcnTheme(shadcnV3);
    expect(light.get('font-sans')).toBe('Geist, sans-serif');
    expect(notes).toContain('--font-sans is Geist, sans-serif: the theme must load this font.');
    expect(notes).toContain('Ignored: --shadow-sm.');
  });

  it('keeps white text on a saturated primary when white is enough', () => {
    // The red theme of shadcn v4: its primary is under 4.5:1 on the page, so it is darkened, and
    // white text passes on the darkened red.
    const red = shadcnNeutral
      .replace('--primary: oklch(0.205 0 0);', '--primary: oklch(0.637 0.237 25.331);')
      .replace(
        '--primary-foreground: oklch(0.985 0 0);',
        '--primary-foreground: oklch(0.971 0.013 17.38);',
      );
    const { light } = importShadcnTheme(red);
    expect(light.get('primary')).not.toBe('oklch(0.637 0.237 25.331)');
    const ink = parseColor(light.get('primary-foreground') ?? '');
    expect(ink?.lch[0]).toBeGreaterThan(0.9);
    expect(
      contrastRatio(light.get('primary-foreground') ?? '', light.get('primary') ?? ''),
    ).toBeGreaterThanOrEqual(minTextContrast);
  });

  it('lays translucent text over the page, and says so', () => {
    const faint = shadcnNeutral.replace(
      '--muted-foreground: oklch(0.556 0 0);',
      '--muted-foreground: oklch(0 0 0 / 40%);',
    );
    const { light, notes } = importShadcnTheme(faint);
    expect(light.get('muted-foreground')).toMatch(/^oklch\([\d.]+ [\d.]+ [\d.]+\)$/);
    expect(
      contrastRatio(light.get('muted-foreground') ?? '', light.get('muted') ?? ''),
    ).toBeGreaterThanOrEqual(minTextContrast);
    expect(notes.some((note) => note.startsWith('light: --muted-foreground set to'))).toBe(true);
  });

  it('reports a field edge it cannot bring to 3:1', () => {
    // A dark grey card on a white page: no edge color is 3:1 on both.
    const split = shadcnNeutral.replace('--card: oklch(1 0 0);', '--card: oklch(0.44 0 0);');
    const { notes } = importShadcnTheme(split);
    expect(notes.some((note) => /^light: --input on --\w+ stays under 3:1\.$/.test(note))).toBe(
      true,
    );
  });

  it('reads a last declaration without its semicolon', () => {
    const css = shadcnNeutral.replace(
      '--ring: oklch(0.708 0 0);\n}',
      '--ring: oklch(0.708 0 0)\n}',
    );
    expect(importShadcnTheme(css).light.get('ring')).toBe('oklch(0.708 0 0)');
  });

  it('refuses a theme without a dark block or a required variable', () => {
    expect(() => importShadcnTheme(':root { --background: #fff; }')).toThrow('No .dark block');
    expect(() => importShadcnTheme(shadcnNeutral.replace('--muted: oklch(0.97 0 0);', ''))).toThrow(
      'The light block has no --muted.',
    );
  });
});

describe('writing a palette', () => {
  const imported = importShadcnTheme(shadcnNeutral);

  it('answers to its own selector, and to the theme alone when it is the default', () => {
    const own = paletteCss('spare', 'neutral', imported, false);
    expect(
      readVariables(own, ':root[data-theme="spare"][data-palette="neutral"]').get('background'),
    ).toBe('oklch(1 0 0)');
    expect(readVariables(own, ':root[data-theme="spare"]').size).toBe(0);

    const first = paletteCss('spare', 'neutral', imported, true);
    expect(readVariables(first, ':root[data-theme="spare"].dark').get('background')).toBe(
      'oklch(0.145 0 0)',
    );
  });

  it('replaces a palette imported again instead of adding it twice', () => {
    const header = '/* Palettes of the `spare` theme. */\n';
    const once = upsertPalette(header, 'neutral', paletteCss('spare', 'neutral', imported, false));
    const other = upsertPalette(once, 'ocean', paletteCss('spare', 'ocean', imported, false));
    const twice = upsertPalette(other, 'neutral', paletteCss('spare', 'neutral', imported, false));
    expect(twice.match(/\[data-palette="neutral"\] \{/g)).toHaveLength(1);
    expect(twice.match(/\[data-palette="ocean"\] \{/g)).toHaveLength(1);
    expect(twice.startsWith(header)).toBe(true);
  });

  it('adds the palette to the catalog once', () => {
    const catalog = "  spare: { palettes: ['default'] },\n";
    const added = addToCatalog(catalog, 'spare', 'neutral');
    expect(added).toBe("  spare: { palettes: ['default', 'neutral'] },\n");
    expect(addToCatalog(added, 'spare', 'neutral')).toBe(added);
    expect(() => addToCatalog(catalog, 'tech', 'neutral')).toThrow('No tech entry');
  });

  it('adds the palette to a list the formatter folded', () => {
    const folded = "  spare: {\n    palettes: [\n      'default',\n      'ocean',\n    ],\n  },\n";
    expect(addToCatalog(folded, 'spare', 'neutral')).toContain(
      "palettes: ['default', 'ocean', 'neutral']",
    );
  });
});
