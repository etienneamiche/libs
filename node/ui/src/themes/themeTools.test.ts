// @vitest-environment node
import { describe, expect, it } from 'vitest';
import { contrastRatio, readVariables, resolveVariables } from './themeTools.js';

const css = `/* header */
:root[data-theme="x"] {
  --background: var(--x-bg);
  --radius: 0rem;
}

/* default palette */
:root[data-theme="x"],
:root[data-theme="x"][data-palette="one"] {
  --x-bg: oklch(1 0 0);
}

:root[data-theme="x"][data-palette="one"].dark {
  --x-bg: oklch(0.2 0.01 281);
}
`;

describe('readVariables', () => {
  it('merges every rule whose selector list holds the selector', () => {
    expect([...readVariables(css, ':root[data-theme="x"]')]).toEqual([
      ['background', 'var(--x-bg)'],
      ['radius', '0rem'],
      ['x-bg', 'oklch(1 0 0)'],
    ]);
    expect(readVariables(css, ':root[data-theme="x"][data-palette="one"].dark').get('x-bg')).toBe(
      'oklch(0.2 0.01 281)',
    );
  });

  it('returns nothing for a selector the stylesheet does not use', () => {
    expect(readVariables(css, '.dark').size).toBe(0);
  });
});

describe('resolveVariables', () => {
  it('replaces the references it can resolve and keeps the others', () => {
    const resolved = resolveVariables(
      new Map([
        ['background', 'var(--x-bg)'],
        ['x-bg', 'oklch(1 0 0)'],
        ['ring', 'var(--missing)'],
      ]),
    );
    expect(resolved.get('background')).toBe('oklch(1 0 0)');
    expect(resolved.get('ring')).toBe('var(--missing)');
  });
});

describe('contrastRatio', () => {
  it('goes from 1 for the same color to 21 for black on white', () => {
    expect(contrastRatio('oklch(0.5 0.1 200)', 'oklch(0.5 0.1 200)')).toBeCloseTo(1);
    expect(contrastRatio('oklch(0 0 0)', 'oklch(1 0 0)')).toBeCloseTo(21, 1);
  });

  it('has no value for a translucent color or another notation', () => {
    expect(contrastRatio('oklch(1 0 0 / 10%)', 'oklch(0 0 0)')).toBeUndefined();
    expect(contrastRatio('#ffffff', 'oklch(0 0 0)')).toBeUndefined();
  });
});
