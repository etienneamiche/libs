import { render, screen } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ReportButton } from './report-button.js';

const reason = 'Reporting opens once the feedback service exists';

describe('ReportButton', () => {
  it('stays unavailable without onReport, and says why', async () => {
    render(<ReportButton label="Report a problem" unavailableReason={reason} />);
    const button = screen.getByRole('button', { name: 'Report a problem' });
    expect(button).toHaveAttribute('aria-disabled', 'true');
    expect(button).toHaveAccessibleDescription(reason);

    await userEvent.hover(button);
    expect(await screen.findByRole('tooltip')).toHaveTextContent(reason);
  });

  it('opens the report form when onReport is given', async () => {
    const onReport = vi.fn();
    render(
      <ReportButton label="Report a problem" unavailableReason={reason} onReport={onReport} />,
    );
    const button = screen.getByRole('button', { name: 'Report a problem' });
    expect(button).not.toHaveAttribute('aria-disabled');
    await userEvent.click(button);
    expect(onReport).toHaveBeenCalledOnce();
  });
});
