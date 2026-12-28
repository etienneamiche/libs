import { MonitorIcon, MoonIcon, SunIcon } from 'lucide-react';
import type { ThemeName } from '../themes/catalog.js';
import { type AppearanceMode, useAppearance } from '../themes/useAppearance.js';
import { Button } from './button.js';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from './dropdown-menu.js';

const modeIcons = { light: SunIcon, dark: MoonIcon, system: MonitorIcon };

export type AppearanceMenuProps = {
  /** The app's theme, the same as the one given to `useAppearance`. */
  theme: ThemeName;
  /** Accessible name of the button, e.g. "Appearance". */
  label: string;
  /** Text of the light mode, e.g. "Light". */
  lightLabel: string;
  /** Text of the dark mode, e.g. "Dark". */
  darkLabel: string;
  /** Text of the mode that follows the operating system, e.g. "System". */
  systemLabel: string;
};

/** Icon button that opens the choice between light, dark and system. */
export function AppearanceMenu({
  theme,
  label,
  lightLabel,
  darkLabel,
  systemLabel,
}: AppearanceMenuProps) {
  const { mode, setMode } = useAppearance(theme);
  const ModeIcon = modeIcons[mode];
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="icon" aria-label={label}>
          <ModeIcon aria-hidden="true" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent>
        <DropdownMenuRadioGroup
          value={mode}
          onValueChange={(value) => setMode(value as AppearanceMode)}
        >
          <DropdownMenuRadioItem value="light">{lightLabel}</DropdownMenuRadioItem>
          <DropdownMenuRadioItem value="dark">{darkLabel}</DropdownMenuRadioItem>
          <DropdownMenuRadioItem value="system">{systemLabel}</DropdownMenuRadioItem>
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
