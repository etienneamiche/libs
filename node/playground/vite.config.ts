import babel from '@rolldown/plugin-babel';
import tailwindcss from '@tailwindcss/vite';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  // Relative paths, so the built page also works from a subfolder (GitHub Pages, phase 10).
  base: './',
  plugins: [react(), babel({ presets: [reactCompilerPreset()] }), tailwindcss()],
  // The block services/repos.yaml gives to libs (ports registry, services cadrage §3).
  server: { port: 5200, strictPort: true },
  preview: { port: 5200, strictPort: true },
});
