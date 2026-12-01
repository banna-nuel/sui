import { defineConfig } from 'vitest/config';

// Pruebas unitarias del frontend. Las de punta a punta (carpeta e2e) las corre Playwright.
export default defineConfig({
  test: {
    environment: 'jsdom',
    include: ['src/**/*.test.ts', 'src/**/*.test.tsx'],
  },
});
