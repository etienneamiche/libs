/* Helpers of the theme test: read the variables a stylesheet sets for a selector, resolve the
   `var()` references between them, and measure the contrast of two oklch colors. */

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
  ['primary', 'card'],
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

/** WCAG AA contrast for the edge of a control (1.4.11, non-text contrast). */
export const minEdgeContrast = 3;

/** Control edges and the backgrounds they sit on: each pair needs `minEdgeContrast`. */
export const edgePairs = [
  ['input', 'background'],
  ['input', 'card'],
] as const;

/**
 * Variables set by every rule whose selector list contains `selector`, in file order: a later
 * rule overrides an earlier one, as in the browser.
 */
export function readVariables(css: string, selector: string): Map<string, string> {
  const variables = new Map<string, string>();
  const withoutComments = css.replace(/\/\*[\s\S]*?\*\//g, '');
  for (const rule of withoutComments.matchAll(/([^{}]+)\{([^{}]*)\}/g)) {
    const selectors = (rule[1] ?? '').split(',').map((part) => part.trim());
    if (!selectors.includes(selector)) continue;
    for (const declaration of (rule[2] ?? '').matchAll(/--([a-z0-9-]+):\s*([^;]+);/g)) {
      variables.set(declaration[1] ?? '', (declaration[2] ?? '').trim());
    }
  }
  return variables;
}

/** The variables with each `var(--name)` replaced by its value, when the map has one. */
export function resolveVariables(variables: ReadonlyMap<string, string>): Map<string, string> {
  const resolve = (value: string, depth: number): string =>
    depth > 10
      ? value
      : value.replace(/var\(--([a-z0-9-]+)\)/g, (whole, name: string) => {
          const next = variables.get(name);
          return next === undefined ? whole : resolve(next, depth + 1);
        });
  return new Map([...variables].map(([name, value]) => [name, resolve(value, 0)]));
}

const oklchPattern = /^oklch\(([\d.]+) ([\d.]+) ([\d.]+)\)$/;

/** WCAG relative luminance of an opaque oklch color, clipped to sRGB; undefined otherwise. */
function relativeLuminance(value: string): number | undefined {
  const match = oklchPattern.exec(value.trim());
  if (!match) return undefined;
  const [l, c, h] = match.slice(1, 4).map(Number) as [number, number, number];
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
