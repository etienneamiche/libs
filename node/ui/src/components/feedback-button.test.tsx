import { render, screen } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { FeedbackButton } from './feedback-button.js';

const reason = 'Reporting opens once the feedback service exists';

describe('FeedbackButton', () => {
  it('stays unavailable without onReport, and says why to screen readers', () => {
    render(<FeedbackButton label="Report a problem" unavailableReason={reason} />);
    const button = screen.getByRole('button', { name: 'Report a problem' });
    expect(button).toHaveAttribute('aria-disabled', 'true');
    expect(button).toHaveAccessibleDescription(reason);
  });

  it("keeps the app's own description alongside the reason", () => {
    render(
      <>
        <p id="hint">Opens in a new panel</p>
        <FeedbackButton
          label="Report a problem"
          unavailableReason={reason}
          aria-describedby="hint"
        />
        <FeedbackButton
          label="Send feedback"
          unavailableReason={reason}
          onReport={() => {}}
          aria-describedby="hint"
        />
      </>,
    );
    expect(screen.getByRole('button', { name: 'Report a problem' })).toHaveAccessibleDescription(
      `Opens in a new panel ${reason}`,
    );
    expect(screen.getByRole('button', { name: 'Send feedback' })).toHaveAccessibleDescription(
      'Opens in a new panel',
    );
  });

  it('shows why on hover', async () => {
    render(<FeedbackButton label="Report a problem" unavailableReason={reason} />);
    await userEvent.hover(screen.getByRole('button', { name: 'Report a problem' }));
    expect(await screen.findByRole('tooltip')).toHaveTextContent(reason);
  });

  it('shows why on click or tap, where there is no hover', async () => {
    render(<FeedbackButton label="Report a problem" unavailableReason={reason} />);
    await userEvent.pointer({
      keys: '[TouchA]',
      target: screen.getByRole('button', { name: 'Report a problem' }),
    });
    expect(await screen.findByRole('tooltip')).toHaveTextContent(reason);
  });

  it('never submits the form around it', async () => {
    const onSubmit = vi.fn((event: SubmitEvent) => event.preventDefault());
    render(
      <form onSubmit={(event) => onSubmit(event.nativeEvent as SubmitEvent)}>
        <FeedbackButton label="Report a problem" unavailableReason={reason} />
      </form>,
    );
    await userEvent.click(screen.getByRole('button', { name: 'Report a problem' }));
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('opens the feedback form when onReport is given', async () => {
    const onReport = vi.fn();
    render(
      <FeedbackButton label="Report a problem" unavailableReason={reason} onReport={onReport} />,
    );
    const button = screen.getByRole('button', { name: 'Report a problem' });
    expect(button).not.toHaveAttribute('aria-disabled');
    expect(button).not.toHaveAccessibleDescription(reason);
    await userEvent.click(button);
    expect(onReport).toHaveBeenCalledOnce();
  });
});
