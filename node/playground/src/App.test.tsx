import { render, screen } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { afterEach, describe, expect, it } from 'vitest';
import { App } from './App';

const root = document.documentElement;
const pressed = (name: string) => screen.getByRole('button', { name, pressed: true });

describe('App', () => {
  afterEach(() => {
    localStorage.clear();
    root.classList.remove('dark');
  });

  it('starts on the tech theme, its default palette and the system mode', () => {
    render(<App />);
    expect(pressed('Tech')).toBeVisible();
    expect(pressed('Aero')).toBeVisible();
    expect(pressed('Système')).toBeVisible();
    expect(root.dataset.theme).toBe('tech');
    expect(root.dataset.palette).toBe('aero');
  });

  it('switches palette and mode', async () => {
    const user = userEvent.setup();
    render(<App />);
    await user.click(screen.getByRole('button', { name: 'Rally' }));
    await user.click(screen.getByRole('button', { name: 'Sombre' }));
    expect(root.dataset.palette).toBe('rally');
    expect(root).toHaveClass('dark');
    expect(pressed('Rally')).toBeVisible();
  });

  it("offers each theme's own palettes", async () => {
    const user = userEvent.setup();
    render(<App />);
    await user.click(screen.getByRole('button', { name: 'App' }));
    expect(root.dataset.theme).toBe('app');
    expect(pressed('Encre')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Émeraude' })).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Rally' })).not.toBeInTheDocument();
  });

  it('keeps the toolbar and the appearance menu in step', async () => {
    const user = userEvent.setup();
    render(<App />);
    await user.click(screen.getByRole('button', { name: "Choisir l'apparence" }));
    await user.click(screen.getByRole('menuitemradio', { name: 'Sombre' }));
    expect(pressed('Sombre')).toBeVisible();

    await user.click(screen.getByRole('button', { name: 'Clair' }));
    await user.click(screen.getByRole('button', { name: "Choisir l'apparence" }));
    expect(screen.getByRole('menuitemradio', { checked: true })).toHaveAccessibleName('Clair');
  });

  it('shows every component group', () => {
    render(<App />);
    for (const name of [
      'Boutons',
      'Badges',
      'Alertes',
      'Carte',
      'Champs',
      'Formulaire',
      'Superpositions',
      'Apparence',
    ]) {
      expect(screen.getByRole('heading', { name })).toBeVisible();
    }
  });
});
