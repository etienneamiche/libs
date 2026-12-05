import { MessageSquareWarningIcon } from 'lucide-react';
import { useId, useRef, useState } from 'react';
import { cn } from '../lib/cn.js';
import { Button, type ButtonProps } from './button.js';
import { Tooltip, TooltipContent, TooltipTrigger } from './tooltip.js';

export type FeedbackButtonProps = Omit<
  ButtonProps,
  'asChild' | 'children' | 'disabled' | 'onClick' | 'type'
> & {
  /** Button text, e.g. "Report a problem". */
  label: string;
  /**
   * Opens the feedback form. Until the `feedback` service exists, apps leave it out: the button
   * then stays unavailable and `unavailableReason` explains why.
   */
  onReport?: () => void;
  /** Why the button is unavailable: shown on hover, focus or tap, and read by screen readers. */
  unavailableReason: string;
};

/** Report a bug or ask for a feature, from any app of the ecosystem (cadrage §10). */
export function FeedbackButton({
  label,
  onReport,
  unavailableReason,
  variant = 'outline',
  size = 'sm',
  className,
  'aria-describedby': describedBy,
  ...props
}: FeedbackButtonProps) {
  const reasonId = useId();
  const [reasonShown, setReasonShown] = useState(false);
  // Radix closes a tooltip when its trigger is clicked, right after our click handler opened it.
  // That close is ignored, so a click or a tap shows the reason where there is no hover.
  const openedByClick = useRef(false);
  const showReason = () => {
    openedByClick.current = true;
    setReasonShown(true);
    queueMicrotask(() => {
      openedByClick.current = false;
    });
  };
  const onReasonOpenChange = (open: boolean) => {
    if (!open && openedByClick.current) return;
    setReasonShown(open);
  };
  const available = onReport !== undefined;

  // The app's props come first, so they cannot override the availability state below.
  const button = (
    <Button
      {...props}
      type="button"
      variant={variant}
      size={size}
      data-slot="feedback-button"
      className={cn(!available && 'cursor-not-allowed opacity-50', className)}
      // aria-disabled rather than disabled: a disabled button gets no hover, focus or tap, so
      // nothing could explain why it is unavailable.
      aria-disabled={available ? undefined : true}
      aria-describedby={available ? describedBy : [describedBy, reasonId].filter(Boolean).join(' ')}
      onClick={available ? onReport : showReason}
    >
      <MessageSquareWarningIcon aria-hidden="true" />
      {label}
    </Button>
  );
  if (available) return button;
  return (
    <>
      <Tooltip open={reasonShown} onOpenChange={onReasonOpenChange}>
        <TooltipTrigger asChild>{button}</TooltipTrigger>
        <TooltipContent>{unavailableReason}</TooltipContent>
      </Tooltip>
      <span id={reasonId} hidden>
        {unavailableReason}
      </span>
    </>
  );
}
