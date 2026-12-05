import { Label } from '@marblestudio/ui';
import {
  readThemeVariables,
  type ThemeMode,
  writeThemeVariables,
} from '@marblestudio/ui/theme-tools';
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { ColorField } from './ColorField';
import { ContrastList } from './ContrastList';

type ThemeEditorProps = {
  /** The theme stylesheet being edited. */
  css: string;
  mode: ThemeMode;
  onChange: (css: string) => void;
};

/** The variables of one mode of the theme, and the contrast they give. */
export function ThemeEditor({ css, mode, onChange }: ThemeEditorProps) {
  const { t } = useTranslation();
  const radiusId = useId();
  const variables = readThemeVariables(css, mode);
  const set = (name: string, value: string) =>
    onChange(writeThemeVariables(css, mode, new Map([[name, value]])));
  const radius = variables.get('radius');

  return (
    <div className="grid gap-6">
      <ContrastList variables={variables} />
      <section aria-labelledby="variables-title" className="grid gap-2">
        <h2 id="variables-title" className="font-semibold text-sm">
          {t('editor.title')} ({mode === 'dark' ? t('editor.dark') : t('editor.light')})
        </h2>
        {radius !== undefined && (
          <div className="grid grid-cols-[1fr_auto] items-center gap-2">
            <Label htmlFor={radiusId}>{t('editor.radius')}</Label>
            <span className="font-mono text-xs">{radius}</span>
            <input
              id={radiusId}
              type="range"
              min={0}
              max={1.5}
              step={0.125}
              value={Number.parseFloat(radius)}
              onChange={(event) => set('radius', `${event.target.value}rem`)}
              className="col-span-2 accent-primary"
            />
          </div>
        )}
        {[...variables]
          .filter(([name]) => name !== 'radius')
          .map(([name, value]) => (
            <ColorField key={name} name={name} value={value} onChange={(next) => set(name, next)} />
          ))}
      </section>
    </div>
  );
}
