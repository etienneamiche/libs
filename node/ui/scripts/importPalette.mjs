// Adds a standard shadcn theme (its `:root` and `.dark` variables) as a palette of one of our
// themes: `pnpm import:palette --theme spare --palette ocean --from path/to/theme.css`.
// It writes the palette into `src/themes/<theme>/palettes.css`, replacing it if it is already
// there, adds its name to `src/themes/catalog.ts`, and lists what it derived or adjusted.

import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { themeCatalog } from '../dist/themes/catalog.js';
import {
  addToCatalog,
  importShadcnTheme,
  paletteCss,
  upsertPalette,
} from '../dist/themes/shadcnTheme.js';

const say = (line) => process.stdout.write(`${line}\n`);
const fail = (line, code) => {
  process.stderr.write(`${line}\n`);
  process.exit(code);
};

const { values } = parseArgs({
  options: {
    theme: { type: 'string' },
    palette: { type: 'string' },
    from: { type: 'string' },
  },
});
const { theme, palette, from } = values;
if (!theme || !palette || !from) {
  fail('Usage: pnpm import:palette --theme <theme> --palette <name> --from <theme.css>', 2);
}
if (!(theme in themeCatalog)) {
  fail(`Unknown theme "${theme}": ${Object.keys(themeCatalog).join(', ')}.`, 2);
}
if (!/^[a-z][a-z0-9-]*$/.test(palette)) {
  fail(`Palette names are lowercase words: "${palette}" is not one.`, 2);
}

const ui = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const palettesFile = resolve(ui, 'src/themes', theme, 'palettes.css');
const catalogFile = resolve(ui, 'src/themes/catalog.ts');
// pnpm runs the script in the package folder; the path is the one typed by the user.
const source = resolve(process.env.INIT_CWD ?? process.cwd(), from);

if (!existsSync(palettesFile)) {
  fail(`${palettesFile} does not exist: the ${theme} theme keeps no palettes file.`, 1);
}

let imported;
try {
  imported = importShadcnTheme(readFileSync(source, 'utf8'));
} catch (error) {
  fail(`Cannot import ${source}: ${error instanceof Error ? error.message : error}`, 1);
}

const palettes = themeCatalog[theme].palettes;
const isDefault = palettes[0] === palette;
writeFileSync(
  palettesFile,
  upsertPalette(
    readFileSync(palettesFile, 'utf8'),
    palette,
    paletteCss(theme, palette, imported, isDefault),
  ),
);
writeFileSync(catalogFile, addToCatalog(readFileSync(catalogFile, 'utf8'), theme, palette));

say(`Palette "${palette}" of the ${theme} theme written to ${palettesFile}.`);
for (const note of imported.notes) say(`- ${note}`);
say('Then: pnpm lint:fix and pnpm test in node/, and a look in the playground (pnpm dev).');
