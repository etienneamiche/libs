import { MessageSquareWarningIcon } from 'lucide-react';
import { cn } from '../lib/cn.js';
import { Button, type ButtonProps } from './button.js';
import { Tooltip, TooltipContent, TooltipTrigger } from './tooltip.js';

export type ReportButtonProps = Omit<ButtonProps, 'children' | 'onClick' | 'disabled'> & {
  /** Button text, e.g. "Report a problem". */
  label: string;
  /**
   * Opens the report form. Until the `feedback` service exists, apps leave it out: the button
   * then stays disabled and `unavailableReason` explains why.
   */
  onReport?: () => void;
  /** Shown on hover and read by screen readers while the button is disabled. */
  unavailableReason: string;
};

/** Report a bug or ask for a feature, from any app of the ecosystem. */
export function ReportButton({
  label,
  onReport,
  unavailableReason,
  variant = 'outline',
  size = 'sm',
  className,
  ...props
}: ReportButtonProps) {
  const button = (
    <Button
      variant={variant}
      size={size}
      onClick={onReport}
      aria-disabled={onReport ? undefined : true}
      aria-description={onReport ? undefined : unavailableReason}
      data-slot="report-button"
      className={cn(!onReport && 'cursor-not-allowed opacity-50', className)}
      {...props}
    >
      <MessageSquareWarningIcon aria-hidden="true" />
      {label}
    </Button>
  );
  if (onReport) return button;
  // aria-disabled rather than disabled: a disabled button gets no hover or focus, so its
  // tooltip could never explain why it is unavailable.
  return (
    <Tooltip>
      <TooltipTrigger asChild>{button}</TooltipTrigger>
      <TooltipContent>{unavailableReason}</TooltipContent>
    </Tooltip>
  );
}
