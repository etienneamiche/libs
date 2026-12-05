import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    environment: 'jsdom',
    setupFiles: ['./vitest.setup.ts'],
    // Without it, Vitest replaces CSS imports with empty strings, `?raw` theme sources included.
    css: { include: [/themes\/.+\.css/] },
  },
});
