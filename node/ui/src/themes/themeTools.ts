/* Theme helpers shared by the theme test and the playground: read, edit and check a theme
   stylesheet, so both apply the same contrast rule. */

/** Light variables live in `:root`, dark ones in `.dark`. */
export type ThemeMode = 'light' | 'dark';

export const themeSelectors: Readonly<Record<ThemeMode, string>> = {
  light: ':root',
  dark: '.dark',
};

/** WCAG AA contrast for normal text. */
export const minTextContrast = 4.5;

/** Text and the backgrounds it is drawn on, colored text included: each pair needs `minTextContrast`. */
export const textPairs = [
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

const declaration = /^(\s*--([a-z0-9-]+):\s*)([^;]+);/gm;

/** Start and end of the body of the first `<selector> { … }` block, or undefined without one. */
function blockRange(css: string, selector: string): [number, number] | undefined {
  const open = css.indexOf(`${selector} {`);
  if (open === -1) return undefined;
  const start = open + selector.length + 2;
  return [start, css.indexOf('}', start)];
}

/** Variables declared for a mode, with their raw values, in file order. */
export function readThemeVariables(css: string, mode: ThemeMode): Map<string, string> {
  const range = blockRange(css, themeSelectors[mode]);
  if (!range) return new Map();
  const found = css.slice(...range).matchAll(declaration);
  return new Map([...found].map((m) => [m[2] ?? '', (m[3] ?? '').trim()]));
}

/** The stylesheet with the given values written for a mode; everything else is kept as is. */
export function writeThemeVariables(
  css: string,
  mode: ThemeMode,
  values: ReadonlyMap<string, string>,
): string {
  const range = blockRange(css, themeSelectors[mode]);
  if (!range) return css;
  const body = css
    .slice(...range)
    .replace(
      declaration,
      (whole, prefix: string, name: string) =>
        `${prefix}${values.get(name) ?? whole.slice(prefix.length, -1)};`,
    );
  return css.slice(0, range[0]) + body + css.slice(range[1]);
}

/** An oklch color: lightness 0–1, chroma, hue in degrees, and the alpha as written (`10%`), if any. */
export type Oklch = { l: number; c: number; h: number; alpha?: string };

const oklchPattern = /^oklch\(([\d.]+) ([\d.]+) ([\d.]+)(?: \/ ([\d.]+%?))?\)$/;

export function parseOklch(value: string): Oklch | undefined {
  const match = oklchPattern.exec(value.trim());
  if (!match) return undefined;
  const [l, c, h] = match.slice(1, 4).map(Number) as [number, number, number];
  return match[4] === undefined ? { l, c, h } : { l, c, h, alpha: match[4] };
}

const round = (x: number, digits: number): number => Number(x.toFixed(digits));

export function formatOklch({ l, c, h, alpha }: Oklch): string {
  const color = `${round(l, 3)} ${round(c, 3)} ${round(h, 1)}`;
  return alpha === undefined ? `oklch(${color})` : `oklch(${color} / ${alpha})`;
}

/** WCAG relative luminance of an opaque oklch color, clipped to sRGB; undefined otherwise. */
export function relativeLuminance(value: string): number | undefined {
  const color = parseOklch(value);
  if (!color || color.alpha !== undefined) return undefined;
  const { l, c, h } = color;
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

/** WCAG contrast ratio of two opaque oklch colors (1 to 21); undefined if either is not one. */
export function contrastRatio(foreground: string, background: string): number | undefined {
  const fg = relativeLuminance(foreground);
  const bg = relativeLuminance(background);
  if (fg === undefined || bg === undefined) return undefined;
  return (Math.max(fg, bg) + 0.05) / (Math.min(fg, bg) + 0.05);
}
