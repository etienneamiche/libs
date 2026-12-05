import { act, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Toaster, toast } from './sonner.js';

describe('Toaster', () => {
  it('names its area and close buttons from its props, not in English', async () => {
    render(<Toaster containerLabel="Avis" closeLabel="Fermer" closeButton />);
    act(() => {
      toast('Facture enregistrée');
    });
    expect(await screen.findByText('Facture enregistrée')).toBeInTheDocument();
    expect(screen.getByRole('region', { name: /^Avis/ })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Fermer' })).toBeInTheDocument();
    expect(screen.queryByText(/Notifications|Close toast/)).not.toBeInTheDocument();
  });
});
