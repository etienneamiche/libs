import { describe, expect, it } from 'vitest';
import { cn } from './cn';

describe('cn', () => {
  it('garde la dernière classe en conflit', () => {
    expect(cn('px-2 text-sm', 'px-4')).toBe('text-sm px-4');
  });

  it('ignore les valeurs fausses', () => {
    expect(cn('a', false, undefined, null, 'b')).toBe('a b');
  });
});
