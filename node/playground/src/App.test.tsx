import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { readThemeVariables } from '@marblestudio/ui/theme-tools';
import { fireEvent, render, screen, within } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { App } from './App';

/** A theme stylesheet as it is on disk, in the ui package (tests run from `node/playground`). */
const themeFile = (name: string): string =>
  readFileSync(join(process.cwd(), '..', 'ui', 'src', 'themes', `${name}.css`), 'utf8');

/** The row of the contrast list for a text/background pair. */
const contrastRow = (fg: string, bg: string): HTMLElement => {
  const row = screen.getByText(`${fg} sur ${bg}`).closest('li');
  if (!row) throw new Error(`no contrast row for ${fg} on ${bg}`);
  return row;
};

describe('App', () => {
  afterEach(() => {
    document.documentElement.classList.remove('dark');
  });

  it('exports the theme on screen exactly as published', async () => {
    const user = userEvent.setup();
    const copy = vi.spyOn(navigator.clipboard, 'writeText');
    render(<App />);
    await user.click(screen.getByRole('button', { name: 'app' }));
    expect(screen.getByRole('button', { name: 'app' })).toHaveAttribute('aria-pressed', 'true');
    await user.click(screen.getByRole('button', { name: 'Copier le CSS' }));
    expect(copy).toHaveBeenCalledWith(themeFile('app'));
  });

  it('flags a text pair that falls under 4,5:1, then resets the theme', async () => {
    const user = userEvent.setup();
    const copy = vi.spyOn(navigator.clipboard, 'writeText');
    render(<App />);
    expect(screen.getByText('Toutes les paires atteignent 4,5:1')).toBeInTheDocument();
    expect(
      within(contrastRow('primary-foreground', 'primary')).getByText('Suffisant'),
    ).toBeVisible();

    fireEvent.change(screen.getByRole('slider', { name: 'primary-foreground : luminosité' }), {
      target: { value: '0.6' },
    });
    expect(
      within(contrastRow('primary-foreground', 'primary')).getByText('Insuffisant'),
    ).toBeVisible();
    expect(screen.getByRole('status')).toHaveTextContent('paire sous 4,5:1');
    expect(screen.getByText('Modifié')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Copier le CSS' }));
    expect(copy).toHaveBeenCalledWith(expect.stringContaining('--primary-foreground: oklch(0.6 '));

    await user.click(screen.getByRole('button', { name: 'Réinitialiser' }));
    expect(screen.queryByText('Modifié')).not.toBeInTheDocument();
    expect(
      within(contrastRow('primary-foreground', 'primary')).getByText('Suffisant'),
    ).toBeVisible();
  });

  it('switches to dark mode and edits the dark variables only', async () => {
    const user = userEvent.setup();
    const copy = vi.spyOn(navigator.clipboard, 'writeText');
    render(<App />);
    await user.click(screen.getByRole('button', { name: 'Mode sombre' }));
    expect(document.documentElement).toHaveClass('dark');
    expect(screen.getByRole('heading', { name: 'Variables du thème (Sombre)' })).toBeVisible();
    // Radius only exists in light mode.
    expect(screen.queryByLabelText('Arrondi (rem)')).not.toBeInTheDocument();

    fireEvent.change(screen.getByRole('slider', { name: 'background : luminosité' }), {
      target: { value: '0.3' },
    });
    await user.click(screen.getByRole('button', { name: 'Copier le CSS' }));
    const exported = copy.mock.lastCall?.[0] ?? '';
    const source = themeFile('tech');
    expect(readThemeVariables(exported, 'dark').get('background')).toMatch(/^oklch\(0\.3 /);
    expect(readThemeVariables(exported, 'light')).toEqual(readThemeVariables(source, 'light'));
  });
});
