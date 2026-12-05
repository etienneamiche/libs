/** The themes of @marblestudio/ui and their palettes; the first palette is the default one. */
export const themeCatalog = {
  tech: { palettes: ['aero', 'rally', 'acid', 'amber', 'braun', 'mono'] },
  app: { palettes: ['ink', 'indigo', 'emerald', 'amber'] },
  spare: { palettes: ['default'] },
} as const satisfies Record<string, { palettes: readonly [string, ...string[]] }>;

export type ThemeName = keyof typeof themeCatalog;

export type PaletteName<T extends ThemeName = ThemeName> =
  (typeof themeCatalog)[T]['palettes'][number];

export const themeNames = Object.keys(themeCatalog) as ThemeName[];

export function defaultPalette<T extends ThemeName>(theme: T): PaletteName<T> {
  return themeCatalog[theme].palettes[0];
}

export function isPalette<T extends ThemeName>(theme: T, value: unknown): value is PaletteName<T> {
  return (themeCatalog[theme].palettes as readonly unknown[]).includes(value);
}
