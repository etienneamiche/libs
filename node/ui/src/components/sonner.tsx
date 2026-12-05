import type * as React from 'react';
import { Toaster as Sonner, type ToasterProps as SonnerProps } from 'sonner';

export { toast } from 'sonner';

export type ToasterProps = Omit<SonnerProps, 'containerAriaLabel'> & {
  /** Accessible name of the notification area, e.g. "Notifications". */
  containerLabel: string;
  /** Accessible name of each notification's close button, e.g. "Close". */
  closeLabel: string;
};

/** Notification area (sonner) in the theme colors. Mount it once, near the root of the app. */
export function Toaster({ containerLabel, closeLabel, toastOptions, ...props }: ToasterProps) {
  return (
    <Sonner
      className="toaster group"
      style={
        {
          '--normal-bg': 'var(--popover)',
          '--normal-text': 'var(--popover-foreground)',
          '--normal-border': 'var(--border)',
        } as React.CSSProperties
      }
      {...props}
      containerAriaLabel={containerLabel}
      toastOptions={{ ...toastOptions, closeButtonAriaLabel: closeLabel }}
    />
  );
}
