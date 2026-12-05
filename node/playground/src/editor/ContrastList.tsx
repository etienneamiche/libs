import { Badge } from '@marblestudio/ui';
import { contrastRatio, minTextContrast, textPairs } from '@marblestudio/ui/theme-tools';
import { useTranslation } from 'react-i18next';

type ContrastListProps = {
  /** Variables of the mode on screen. */
  variables: ReadonlyMap<string, string>;
};

/** Contrast of each text/background pair of the theme, against the WCAG AA threshold. */
export function ContrastList({ variables }: ContrastListProps) {
  const { t } = useTranslation();
  const rows = textPairs.map(([fg, bg]) => {
    const fgValue = variables.get(fg) ?? '';
    const bgValue = variables.get(bg) ?? '';
    const ratio = contrastRatio(fgValue, bgValue);
    return {
      fg,
      bg,
      fgValue,
      bgValue,
      ratio,
      pass: ratio !== undefined && ratio >= minTextContrast,
    };
  });
  const failures = rows.filter((row) => !row.pass).length;

  return (
    <section aria-labelledby="contrast-title" className="grid gap-2">
      <h2 id="contrast-title" className="font-semibold text-sm">
        {t('contrast.title')}
      </h2>
      <p role="status" className={failures > 0 ? 'text-destructive text-sm' : 'text-sm'}>
        {failures > 0
          ? t('contrast.failures', { count: failures, min: minTextContrast })
          : t('contrast.allPass', { min: minTextContrast })}
      </p>
      <ul className="grid gap-1">
        {rows.map(({ fg, bg, fgValue, bgValue, ratio, pass }) => (
          <li key={`${fg}/${bg}`} className="flex items-center gap-2 text-xs">
            <span
              aria-hidden="true"
              className="rounded-sm border px-1.5 font-semibold"
              style={{ color: fgValue, background: bgValue }}
            >
              {t('contrast.sample')}
            </span>
            <span className="font-mono">{t('contrast.pair', { fg, bg })}</span>
            <span className="ml-auto tabular-nums">
              {ratio === undefined ? t('contrast.unknown') : t('contrast.ratio', { value: ratio })}
            </span>
            <Badge variant={pass ? 'secondary' : 'destructive'}>
              {pass ? t('contrast.pass') : t('contrast.fail')}
            </Badge>
          </li>
        ))}
      </ul>
    </section>
  );
}
