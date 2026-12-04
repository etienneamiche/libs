import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const src = new URL('../', import.meta.url);
const read = (path: string): string => readFileSync(new URL(path, src), 'utf8');

/** Noms des variables déclarées dans le premier bloc `<selector> { … }` du CSS. */
function declared(css: string, selector: string): string[] {
  const start = css.indexOf(`${selector} {`);
  if (start === -1) return [];
  const body = css.slice(start, css.indexOf('}', start));
  return [...body.matchAll(/^\s*--([a-z0-9-]+):/gm)].map((m) => m[1] ?? '').sort();
}

/** Les variables que la feuille de base relie aux couleurs de Tailwind : chaque thème doit les définir. */
const expected = [
  ...new Set(
    [...read('styles.css').matchAll(/var\(--([a-z0-9-]+)\)/g)]
      .map((m) => m[1] ?? '')
      .filter((name) => name !== 'radius'),
  ),
].sort();

describe.each(['tech', 'app', 'spare'])('thème %s', (theme) => {
  const css = read(`themes/${theme}.css`);

  it('définit toutes les variables en clair, avec le rayon', () => {
    expect(declared(css, ':root')).toEqual([...expected, 'radius'].sort());
  });

  it('définit toutes les variables en sombre', () => {
    expect(declared(css, '.dark')).toEqual(expected);
  });

  it('exprime ses couleurs en oklch', () => {
    const colors = [...css.matchAll(/^\s*--(?!radius)[a-z0-9-]+:\s*([^;]+);/gm)].map(
      (m) => m[1] ?? '',
    );
    expect(colors.every((value) => value.startsWith('oklch('))).toBe(true);
  });
});
