import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Бэкенд — Ts.Api (http://localhost:5080). В сборке UI кладётся в его wwwroot.
const apiOrigin = 'http://localhost:5080';

export default defineConfig({
  plugins: [react()],
  build: {
    outDir: '../Ts.Api/wwwroot',
    emptyOutDir: true,
  },
  server: {
    proxy: {
      '/api': apiOrigin,
      '/hubs': { target: apiOrigin, ws: true },
      '/health': apiOrigin,
    },
  },
});
