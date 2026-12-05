import app from '@marblestudio/ui/themes/app.css?raw';
import spare from '@marblestudio/ui/themes/spare.css?raw';
import tech from '@marblestudio/ui/themes/tech.css?raw';

export const themeNames = ['tech', 'app', 'spare'] as const;

export type ThemeName = (typeof themeNames)[number];

/** The theme stylesheets as published by @marblestudio/ui: the playground starts from them. */
export const sourceThemes: Readonly<Record<ThemeName, string>> = { tech, app, spare };

/** Saves a stylesheet as `<name>.css`, ready to replace `node/ui/src/themes/<name>.css`. */
export function downloadTheme(name: ThemeName, css: string): void {
  const url = URL.createObjectURL(new Blob([css], { type: 'text/css' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = `${name}.css`;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 0);
}
