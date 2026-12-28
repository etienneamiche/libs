import { render, screen } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { afterEach, describe, expect, it } from 'vitest';
import { AppearanceMenu } from './appearance-menu.js';

const root = document.documentElement;

const menu = (
  <AppearanceMenu
    theme="app"
    label="Apparence"
    lightLabel="Clair"
    darkLabel="Sombre"
    systemLabel="Système"
  />
);

describe('AppearanceMenu', () => {
  afterEach(() => {
    localStorage.clear();
    root.removeAttribute('data-theme');
    root.removeAttribute('data-palette');
    root.classList.remove('dark');
  });

  it('offers the three modes, the current one checked', async () => {
    render(menu);
    await userEvent.click(screen.getByRole('button', { name: 'Apparence' }));
    expect(screen.getAllByRole('menuitemradio').map((item) => item.textContent)).toEqual([
      'Clair',
      'Sombre',
      'Système',
    ]);
    expect(screen.getByRole('menuitemradio', { checked: true })).toHaveAccessibleName('Système');
  });

  it('works with the keyboard alone', async () => {
    const user = userEvent.setup();
    render(menu);
    await user.tab();
    expect(screen.getByRole('button', { name: 'Apparence' })).toHaveFocus();

    await user.keyboard('{Enter}');
    expect(screen.getByRole('menuitemradio', { name: 'Clair' })).toHaveFocus();
    await user.keyboard('{ArrowDown}{Enter}');
    expect(screen.queryByRole('menu')).not.toBeInTheDocument();
    expect(root).toHaveClass('dark');
    expect(screen.getByRole('button', { name: 'Apparence' })).toHaveFocus();

    await user.keyboard('{Enter}');
    expect(screen.getByRole('menuitemradio', { checked: true })).toHaveAccessibleName('Sombre');
  });
});
