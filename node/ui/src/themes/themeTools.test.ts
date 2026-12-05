// @vitest-environment node
import { describe, expect, it } from 'vitest';
import {
  contrastRatio,
  formatOklch,
  parseOklch,
  readThemeVariables,
  writeThemeVariables,
} from './themeTools.js';

const css = `/* header */

:root {
  --radius: 0.5rem;
  --background: oklch(1 0 0);
  --foreground: oklch(0.2 0.01 281);
}

.dark {
  --background: oklch(0.2 0.01 281);
  --border: oklch(1 0 0 / 10%);
}
`;

describe('readThemeVariables', () => {
  it('reads the variables of each mode, in file order', () => {
    expect([...readThemeVariables(css, 'light')]).toEqual([
      ['radius', '0.5rem'],
      ['background', 'oklch(1 0 0)'],
      ['foreground', 'oklch(0.2 0.01 281)'],
    ]);
    expect(readThemeVariables(css, 'dark').get('border')).toBe('oklch(1 0 0 / 10%)');
  });

  it('returns nothing for a missing block', () => {
    expect(readThemeVariables('', 'dark').size).toBe(0);
  });
});

describe('writeThemeVariables', () => {
  it('gives back the same stylesheet when nothing changed', () => {
    expect(writeThemeVariables(css, 'light', readThemeVariables(css, 'light'))).toBe(css);
  });

  it('changes only the given variables of the given mode', () => {
    const edited = writeThemeVariables(
      css,
      'dark',
      new Map([['background', 'oklch(0.1 0.02 200)']]),
    );
    expect(readThemeVariables(edited, 'dark').get('background')).toBe('oklch(0.1 0.02 200)');
    expect(readThemeVariables(edited, 'dark').get('border')).toBe('oklch(1 0 0 / 10%)');
    expect(readThemeVariables(edited, 'light').get('background')).toBe('oklch(1 0 0)');
  });
});

describe('oklch', () => {
  it('parses and formats opaque and translucent colors', () => {
    expect(parseOklch('oklch(0.55 0.19 281)')).toEqual({ l: 0.55, c: 0.19, h: 281 });
    expect(parseOklch('oklch(1 0 0 / 10%)')).toEqual({ l: 1, c: 0, h: 0, alpha: '10%' });
    expect(formatOklch({ l: 0.55, c: 0.19, h: 281 })).toBe('oklch(0.55 0.19 281)');
    expect(formatOklch({ l: 1, c: 0, h: 0, alpha: '10%' })).toBe('oklch(1 0 0 / 10%)');
    expect(formatOklch({ l: 0.123456, c: 0.0501, h: 280.04 })).toBe('oklch(0.123 0.05 280)');
  });

  it('rejects other notations', () => {
    expect(parseOklch('#ffffff')).toBeUndefined();
  });
});

describe('contrastRatio', () => {
  it('goes from 1 for the same color to 21 for black on white', () => {
    expect(contrastRatio('oklch(0.5 0.1 200)', 'oklch(0.5 0.1 200)')).toBeCloseTo(1);
    expect(contrastRatio('oklch(0 0 0)', 'oklch(1 0 0)')).toBeCloseTo(21, 1);
  });

  it('has no value for a translucent color', () => {
    expect(contrastRatio('oklch(1 0 0 / 10%)', 'oklch(0 0 0)')).toBeUndefined();
  });
});
