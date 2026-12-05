/* Import of a standard shadcn theme (the `:root` and `.dark` variables that the shadcn themes page,
   tweakcn or a Tailwind template give) as a palette of a theme without a design layer (`spare`).
   Used by `scripts/importPalette.mjs`; kept free of DOM and file access so the tests can drive it. */

import {
  contrastRatio,
  edgePairs,
  minEdgeContrast,
  minTextContrast,
  textPairs,
} from './themeTools.js';

/** The color variables of a palette, as the base stylesheet maps them to Tailwind. */
export const paletteVariables = [
  'background',
  'foreground',
  'card',
  'card-foreground',
  'popover',
  'popover-foreground',
  'primary',
  'primary-foreground',
  'secondary',
  'secondary-foreground',
  'muted',
  'muted-foreground',
  'accent',
  'accent-foreground',
  'destructive',
  'destructive-foreground',
  'border',
  'input',
  'ring',
  'chart-1',
  'chart-2',
  'chart-3',
  'chart-4',
  'chart-5',
  'sidebar',
  'sidebar-foreground',
  'sidebar-primary',
  'sidebar-primary-foreground',
  'sidebar-accent',
  'sidebar-accent-foreground',
  'sidebar-border',
  'sidebar-ring',
] as const;

/** Variables a source theme must set; the others are derived from them. */
const requiredVariables = [
  'background',
  'foreground',
  'primary',
  'primary-foreground',
  'secondary',
  'secondary-foreground',
  'muted',
  'muted-foreground',
  'accent',
  'accent-foreground',
  'destructive',
  'border',
  'input',
] as const;

/** Themes that take imported palettes: those without a design layer of their own, whose look
    comes from the shadcn variables alone (a design theme also reads its own tokens). */
export const importableThemes = ['spare'] as const;

/** Variables kept as they are: shape and fonts. */
const keptVariables = ['radius', 'font-sans', 'font-serif', 'font-mono'] as const;

type Mode = 'light' | 'dark';

export type ImportedPalette = {
  light: Map<string, string>;
  dark: Map<string, string>;
  /** What the import changed or left out, for the person running it. */
  notes: string[];
};

// --- Colors ------------------------------------------------------------------------------------

type Rgb = [number, number, number];

const srgbToLinear = (c: number): number =>
  c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
const linearToSrgb = (c: number): number =>
  c <= 0.0031308 ? 12.92 * c : 1.055 * c ** (1 / 2.4) - 0.055;

function linearRgbToOklch([r, g, b]: Rgb): [number, number, number] {
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
  const L = 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s;
  const A = 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s;
  const B = 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s;
  const C = Math.hypot(A, B);
  const H = ((Math.atan2(B, A) * 180) / Math.PI + 360) % 360;
  return [L, C, H];
}

function oklchToLinearRgb([L, C, H]: [number, number, number]): Rgb {
  const a = C * Math.cos((H * Math.PI) / 180);
  const b = C * Math.sin((H * Math.PI) / 180);
  const l = (L + 0.3963377774 * a + 0.2158037573 * b) ** 3;
  const m = (L - 0.1055613458 * a - 0.0638541728 * b) ** 3;
  const s = (L - 0.0894841775 * a - 1.291485548 * b) ** 3;
  return [
    4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
    -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
    -0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s,
  ];
}

const round = (value: number, digits: number): string => String(Number(value.toFixed(digits)));

function formatOklch([L, C, H]: [number, number, number], alpha = 1): string {
  const chroma = C < 0.0005 ? 0 : C;
  const body = `${round(L, 3)} ${round(chroma, 3)} ${chroma === 0 ? 0 : round(H, 1)}`;
  return alpha < 1 ? `oklch(${body} / ${round(alpha, 3)})` : `oklch(${body})`;
}

/** A parsed color: oklch components and alpha. */
type Color = { lch: [number, number, number]; alpha: number };

/** A CSS number, with an optional unit; `none` (a missing component) reads as 0. */
function number(text: string, unit = ''): number {
  if (text === 'none') return 0;
  const match = /^(-?(?:\d+\.?\d*|\.\d+)(?:e[+-]?\d+)?)([a-z%]*)$/.exec(text);
  if (!match || match[2] !== unit) return Number.NaN;
  return Number(match[1]);
}
/** A number or a percentage, where 100% is `whole`. */
const scaled = (text: string, whole: number): number =>
  text.endsWith('%') ? (number(text.slice(0, -1)) / 100) * whole : number(text);
const fraction = (text: string): number => scaled(text, 1);
const degreesPer: Record<string, number> = {
  '': 1,
  deg: 1,
  turn: 360,
  rad: 180 / Math.PI,
  grad: 0.9,
};
/** An angle in degrees, from 0 to 360. */
function hue(text: string): number {
  if (text === 'none') return 0;
  const unit = /[a-z]*$/.exec(text)?.[0] ?? '';
  const factor = degreesPer[unit];
  if (factor === undefined) return Number.NaN;
  return (((number(text, unit) * factor) % 360) + 360) % 360;
}

function hslToRgb(h: number, s: number, l: number): Rgb {
  const k = (n: number): number => (n + h / 30) % 12;
  const a = s * Math.min(l, 1 - l);
  const f = (n: number): number => l - a * Math.max(-1, Math.min(k(n) - 3, 9 - k(n), 1));
  return [f(0), f(8), f(4)];
}

const fromSrgb = (rgb: Rgb, alpha: number): Color => ({
  lch: linearRgbToOklch(rgb.map(srgbToLinear) as Rgb),
  alpha,
});

/** Components of a color function, split on spaces, commas and the alpha slash. */
function components(inside: string): { parts: string[]; alpha: number } {
  const [main = '', alpha] = inside.split('/');
  const parts = main
    .trim()
    .split(/[\s,]+/)
    .filter(Boolean);
  const commaAlpha = alpha === undefined && parts.length === 4 ? parts.pop() : undefined;
  const alphaText = (alpha ?? commaAlpha)?.trim();
  return { parts, alpha: alphaText === undefined ? 1 : fraction(alphaText) };
}

/** A CSS color in any format a shadcn theme uses, or undefined if it is not one. */
export function parseColor(value: string): Color | undefined {
  const color = readColor(value.trim().toLowerCase());
  if (!color || ![...color.lch, color.alpha].every(Number.isFinite)) return undefined;
  return { lch: color.lch, alpha: Math.min(1, Math.max(0, color.alpha)) };
}

function readColor(text: string): Color | undefined {
  const fn = /^(oklch|rgba?|hsla?)\((.*)\)$/.exec(text);
  if (fn) {
    const { parts, alpha } = components(fn[2] ?? '');
    if (parts.length !== 3) return undefined;
    const [x = '', y = '', z = ''] = parts;
    // In oklch, a chroma of 100% is 0.4.
    if (fn[1] === 'oklch') return { lch: [fraction(x), scaled(y, 0.4), hue(z)], alpha };
    if (fn[1]?.startsWith('rgb')) {
      const channel = (c: string): number => scaled(c, 255) / 255;
      return fromSrgb([channel(x), channel(y), channel(z)], alpha);
    }
    // Saturation and lightness are percentages, written with or without the sign.
    const percent = (c: string): number => (c.endsWith('%') ? fraction(c) : number(c) / 100);
    return fromSrgb(hslToRgb(hue(x), percent(y), percent(z)), alpha);
  }
  const hex = /^#([0-9a-f]{3,4}|[0-9a-f]{6}|[0-9a-f]{8})$/.exec(text)?.[1];
  if (hex) {
    const full = hex.length <= 4 ? [...hex].map((c) => c + c).join('') : hex;
    const byte = (i: number): number => Number.parseInt(full.slice(i, i + 2), 16) / 255;
    return fromSrgb([byte(0), byte(2), byte(4)], full.length === 8 ? byte(6) : 1);
  }
  // shadcn v3: a bare HSL triple, `222.2 84% 4.9%`.
  const bare = /^(\S+)\s+(\S+%)\s+(\S+%)$/.exec(text);
  if (bare) {
    return fromSrgb(
      hslToRgb(hue(bare[1] ?? ''), fraction(bare[2] ?? ''), fraction(bare[3] ?? '')),
      1,
    );
  }
  return undefined;
}

/** A color written in oklch, as our palettes are. */
export function toOklch(value: string): string | undefined {
  const color = parseColor(value);
  return color && formatOklch(color.lch, color.alpha);
}

/** The color laid over an opaque background, as an opaque oklch color. */
function flatten(color: Color, background: Color): [number, number, number] {
  if (color.alpha >= 1) return color.lch;
  const top = oklchToLinearRgb(color.lch).map((c) => linearToSrgb(Math.min(1, Math.max(0, c))));
  const bottom = oklchToLinearRgb(background.lch).map((c) =>
    linearToSrgb(Math.min(1, Math.max(0, c))),
  );
  const mixed = top.map((c, i) => c * color.alpha + (bottom[i] ?? 0) * (1 - color.alpha)) as Rgb;
  return linearRgbToOklch(mixed.map(srgbToLinear) as Rgb);
}

// --- Theme file --------------------------------------------------------------------------------

/** The variables of the first rule whose selector list matches, comments removed. */
function blockVariables(css: string, matches: (selector: string) => boolean): Map<string, string> {
  const variables = new Map<string, string>();
  const withoutComments = css.replace(/\/\*[\s\S]*?\*\//g, '');
  for (const rule of withoutComments.matchAll(/([^{}]+)\{([^{}]*)\}/g)) {
    const selectors = (rule[1] ?? '').split(',').map((part) => part.trim());
    if (!selectors.some(matches)) continue;
    for (const declaration of (rule[2] ?? '').matchAll(/--([a-z0-9-]+)\s*:\s*([^;]+)(?:;|$)/g)) {
      variables.set(declaration[1] ?? '', (declaration[2] ?? '').trim());
    }
    return variables;
  }
  return variables;
}

const pick = (contrastWith: string, options: string[]): string =>
  options.reduce((best, option) =>
    (contrastRatio(option, contrastWith) ?? 0) > (contrastRatio(best, contrastWith) ?? 0)
      ? option
      : best,
  );

/** The variables of one mode, converted, completed and checked. */
function convertMode(
  source: Map<string, string>,
  mode: Mode,
  notes: string[],
): Map<string, string> {
  for (const name of requiredVariables) {
    if (!source.has(name)) throw new Error(`The ${mode} block has no --${name}.`);
  }
  const out = new Map<string, string>();
  for (const [name, value] of source) {
    if ((keptVariables as readonly string[]).includes(name)) {
      if (mode === 'light') out.set(name, value);
      continue;
    }
    if (!(paletteVariables as readonly string[]).includes(name)) continue;
    const color = toOklch(value);
    if (!color) throw new Error(`--${name} (${mode}) is not a color this import reads: ${value}`);
    out.set(name, color);
  }

  const get = (name: string): string => out.get(name) ?? '';
  const derive = (name: string, from: string): void => {
    if (!out.has(name)) out.set(name, get(from));
  };
  derive('card', 'background');
  derive('card-foreground', 'foreground');
  derive('popover', 'card');
  derive('popover-foreground', 'card-foreground');
  if (!out.has('destructive-foreground')) {
    out.set(
      'destructive-foreground',
      pick(get('destructive'), ['oklch(0.985 0 0)', 'oklch(0.145 0 0)']),
    );
    notes.push(`${mode}: --destructive-foreground derived from --destructive.`);
  }

  const before = new Map(out);
  const background = parseColor(get('background'));
  const darkPage = (background?.lch[0] ?? 1) < 0.5;
  // Contrast is measured on opaque colors: a translucent text or field edge is laid over the page.
  const measured = new Set([...textPairs.flat(), ...edgePairs.map(([edge]) => edge)]);
  for (const name of measured) {
    const color = parseColor(get(name));
    if (color && background && color.alpha < 1) {
      out.set(name, formatOklch(flatten(color, background)));
    }
  }

  /** Moves a color toward black or white, away from `awayFrom`, until `ok`: lightness and
      chroma together, by small steps, so that the last step is plain black or white. */
  const nudge = (name: string, ok: (value: string) => boolean, awayFrom: number): void => {
    const color = parseColor(get(name));
    if (!color) return;
    const [L, C, H] = color.lch;
    const end = L < awayFrom ? 0 : 1;
    let value = formatOklch(color.lch);
    for (let step = 1; !ok(value) && step <= 200; step++) {
      const t = step / 200;
      value = formatOklch([L + (end - L) * t, C * (1 - t), H]);
    }
    out.set(name, value);
  };

  // Field edges: opaque, at 3:1 or more on the page and on cards (WCAG 1.4.11).
  nudge(
    'input',
    (value) => edgePairs.every(([, on]) => (contrastRatio(value, get(on)) ?? 0) >= minEdgeContrast),
    darkPage ? 0 : 1,
  );
  // Text: 4.5:1 or more on every background it is drawn on (WCAG 1.4.3). A color that is also
  // a background (the primary under its text) is settled first, so that its text is measured on
  // its final value.
  const backgrounds = new Set<string>(textPairs.map(([, bg]) => bg));
  const ordered = [...textPairs].sort(
    ([a], [b]) => Number(backgrounds.has(b)) - Number(backgrounds.has(a)),
  );
  for (let pass = 0; pass < 4; pass++) {
    for (const [fg, bg] of ordered) {
      if (!out.has(fg) || !out.has(bg)) continue;
      const ratio = contrastRatio(get(fg), get(bg));
      if (ratio !== undefined && ratio >= minTextContrast) continue;
      const backgroundLightness = parseColor(get(bg))?.lch[0] ?? 0.5;
      nudge(
        fg,
        (value) => (contrastRatio(value, get(bg)) ?? 0) >= minTextContrast,
        backgroundLightness,
      );
      // Already at the end of the range (white text on a mid red): the opposite ink instead.
      if ((contrastRatio(get(fg), get(bg)) ?? 0) < minTextContrast) {
        out.set(fg, pick(get(bg), ['oklch(0.985 0 0)', 'oklch(0.145 0 0)']));
      }
    }
  }
  for (const [name, value] of out) {
    if (before.get(name) !== value) {
      notes.push(`${mode}: --${name} set to ${value} for contrast (was ${before.get(name)}).`);
    }
  }

  derive('ring', 'primary');
  const charts = [
    'primary',
    'secondary-foreground',
    'muted-foreground',
    'accent-foreground',
    'destructive',
  ];
  for (const [i, from] of charts.entries()) derive(`chart-${i + 1}`, from);
  derive('sidebar', 'card');
  derive('sidebar-foreground', 'card-foreground');
  derive('sidebar-primary', 'primary');
  derive('sidebar-primary-foreground', 'primary-foreground');
  derive('sidebar-accent', 'accent');
  derive('sidebar-accent-foreground', 'accent-foreground');
  derive('sidebar-border', 'border');
  derive('sidebar-ring', 'ring');

  for (const [fg, bg] of textPairs) {
    if (!out.has(fg) || !out.has(bg)) continue;
    const ratio = contrastRatio(get(fg), get(bg));
    if (ratio === undefined) {
      notes.push(`${mode}: --${fg} on --${bg} cannot be measured: check it by eye.`);
    } else if (ratio < minTextContrast) {
      notes.push(
        `${mode}: --${fg} on --${bg} stays at ${ratio.toFixed(2)}:1, under ${minTextContrast}:1.`,
      );
    }
  }
  for (const [edge, bg] of edgePairs) {
    const ratio = contrastRatio(get(edge), get(bg));
    if (ratio === undefined || ratio < minEdgeContrast) {
      notes.push(`${mode}: --${edge} on --${bg} stays under ${minEdgeContrast}:1.`);
    }
  }
  return out;
}

/** A standard shadcn theme (`:root` and `.dark` blocks) as the two modes of a palette. */
export function importShadcnTheme(css: string): ImportedPalette {
  const notes: string[] = [];
  const lightSource = blockVariables(css, (selector) => selector === ':root');
  const darkSource = blockVariables(
    css,
    (selector) => selector === '.dark' || selector === ':root.dark',
  );
  if (lightSource.size === 0) throw new Error('No :root block with variables.');
  if (darkSource.size === 0) throw new Error('No .dark block with variables.');
  const ignored = [...new Set([...lightSource.keys(), ...darkSource.keys()])].filter(
    (name) =>
      !(paletteVariables as readonly string[]).includes(name) &&
      !(keptVariables as readonly string[]).includes(name),
  );
  if (ignored.length > 0) notes.push(`Ignored: ${ignored.map((name) => `--${name}`).join(', ')}.`);
  for (const font of ['font-sans', 'font-serif', 'font-mono']) {
    const family = lightSource.get(font);
    if (family) notes.push(`--${font} is ${family}: the theme must load this font.`);
  }
  return {
    light: convertMode(lightSource, 'light', notes),
    dark: convertMode(darkSource, 'dark', notes),
    notes,
  };
}

// --- Writing -----------------------------------------------------------------------------------

function block(selectors: string[], variables: Map<string, string>, comment: string): string {
  const lines = [...variables].map(([name, value]) => `  --${name}: ${value};`);
  return `/* ${comment} */\n${selectors.join(',\n')} {\n${lines.join('\n')}\n}\n`;
}

/** The two rules of a palette; the default one also answers to the bare theme selector. */
export function paletteCss(
  theme: string,
  palette: string,
  imported: Pick<ImportedPalette, 'light' | 'dark'>,
  isDefault: boolean,
): string {
  const root = `:root[data-theme="${theme}"]`;
  const own = `${root}[data-palette="${palette}"]`;
  const light = isDefault ? [root, own] : [own];
  const dark = isDefault ? [`${root}.dark`, `${own}.dark`] : [`${own}.dark`];
  return [
    block(light, imported.light, `${palette}, light (imported from a shadcn theme)`),
    block(dark, imported.dark, `${palette}, dark (imported from a shadcn theme)`),
  ].join('\n');
}

/** The palettes file with this palette's rules replaced, or added at the end. */
export function upsertPalette(file: string, palette: string, css: string): string {
  const own = `[data-palette="${palette}"]`;
  const kept = file
    .split(/\n(?=\/\* )/)
    .filter((chunk) => !chunk.includes(own))
    .join('\n')
    .trimEnd();
  return `${kept === '' ? '' : `${kept}\n\n`}${css}`;
}

/** The catalog source with the palette added to the theme's list, if it is not there. */
export function addToCatalog(catalog: string, theme: string, palette: string): string {
  // The formatter may have folded the list over several lines.
  const pattern = new RegExp(`(\\b${theme}:\\s*\\{\\s*palettes:\\s*\\[)([^\\]]*)(\\])`);
  const match = pattern.exec(catalog);
  if (!match) throw new Error(`No ${theme} entry in the catalog.`);
  const names = (match[2] ?? '')
    .split(',')
    .map((name) => name.trim())
    .filter(Boolean);
  if (names.includes(`'${palette}'`)) return catalog;
  return catalog.replace(pattern, `$1${[...names, `'${palette}'`].join(', ')}$3`);
}
