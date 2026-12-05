import { Toaster } from '@marblestudio/ui';
import { render, screen, waitFor } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { ExampleForm } from './ExampleForm';

describe('ExampleForm', () => {
  it('shows each error on its field, in French', async () => {
    const user = userEvent.setup();
    render(<ExampleForm />);
    await user.click(screen.getByRole('button', { name: 'Envoyer' }));

    // Each control points to its message once the message is rendered.
    await waitFor(() => {
      expect(screen.getByRole('textbox', { name: 'Nom' })).toHaveAccessibleDescription(
        'Saisissez au moins 2 caractères.',
      );
      expect(screen.getByRole('combobox', { name: 'Offre' })).toHaveAccessibleDescription(
        'Modifiable à tout moment. Choisissez une offre.',
      );
      expect(
        screen.getByRole('checkbox', { name: "J'accepte les conditions d'utilisation" }),
      ).toHaveAccessibleDescription('Acceptez les conditions pour continuer.');
    });
  });

  it('sends the form once every field is valid', async () => {
    const user = userEvent.setup();
    render(
      <>
        <ExampleForm />
        <Toaster containerLabel="Notifications" closeLabel="Fermer" />
      </>,
    );
    await user.type(screen.getByRole('textbox', { name: 'Nom' }), 'Ada');
    await user.click(screen.getByRole('combobox', { name: 'Offre' }));
    await user.click(screen.getByRole('option', { name: 'Équipe' }));
    await user.click(screen.getByRole('radio', { name: 'Téléphone' }));
    await user.click(screen.getByRole('switch', { name: "Recevoir la lettre d'information" }));
    await user.click(
      screen.getByRole('checkbox', { name: "J'accepte les conditions d'utilisation" }),
    );
    await user.click(screen.getByRole('button', { name: 'Envoyer' }));

    expect(screen.getByRole('textbox', { name: 'Nom' })).toHaveAttribute('aria-invalid', 'false');
    expect(screen.queryByText('Choisissez une offre.')).not.toBeInTheDocument();
    expect(screen.getByRole('radiogroup', { name: 'Être contacté par' })).toBeInTheDocument();
    expect(await screen.findByText('Formulaire envoyé')).toBeInTheDocument();
  });
});
