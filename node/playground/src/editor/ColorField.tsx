import { formatOklch, type Oklch, parseOklch } from '@marblestudio/ui/theme-tools';
import { useTranslation } from 'react-i18next';

type Channel = {
  key: 'l' | 'c' | 'h';
  label: 'lightness' | 'chroma' | 'hue';
  max: number;
  step: number;
};

const channels: readonly Channel[] = [
  { key: 'l', label: 'lightness', max: 1, step: 0.001 },
  { key: 'c', label: 'chroma', max: 0.4, step: 0.001 },
  { key: 'h', label: 'hue', max: 360, step: 1 },
];

type ColorFieldProps = {
  name: string;
  value: string;
  onChange: (value: string) => void;
};

/** One color variable, edited by its oklch lightness, chroma and hue. */
export function ColorField({ name, value, onChange }: ColorFieldProps) {
  const { t } = useTranslation();
  const color = parseOklch(value);
  const set = (key: Channel['key'], channel: number) => {
    if (color) onChange(formatOklch({ ...color, [key]: channel } satisfies Oklch));
  };

  return (
    <fieldset className="grid gap-1 border-b py-2 last:border-b-0">
      <legend className="flex w-full items-center gap-2 font-mono text-xs">
        <span
          aria-hidden="true"
          className="size-4 shrink-0 rounded-sm border"
          style={{ background: value }}
        />
        {name}
        <span className="ml-auto text-muted-foreground">{value}</span>
      </legend>
      {color ? (
        channels.map(({ key, label, max, step }) => (
          <label key={key} className="grid grid-cols-[1.5rem_1fr] items-center gap-2 text-xs">
            <span aria-hidden="true" className="text-muted-foreground uppercase">
              {key}
            </span>
            <input
              type="range"
              min={0}
              max={max}
              step={step}
              value={color[key]}
              aria-label={t('editor.channel', { variable: name, channel: t(`editor.${label}`) })}
              onChange={(event) => set(key, Number(event.target.value))}
              className="accent-primary"
            />
          </label>
        ))
      ) : (
        <p className="text-muted-foreground text-xs">{t('editor.notOklch')}</p>
      )}
    </fieldset>
  );
}
