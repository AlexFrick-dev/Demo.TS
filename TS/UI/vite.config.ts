import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Путь модуля TS — из /host лаунчера (http://localhost:61778/Demo/TS).
// При смене пути в /host SPA пересобирается.
const moduleOrigin = 'http://localhost:61778';
const modulePath = '/Demo/TS';

export default defineConfig({
  plugins: [react()],
  // Абсолютный base: ресурсы грузятся верно с любого клиентского маршрута.
  // В коде доступен как import.meta.env.BASE_URL (basename роутера).
  base: `${modulePath}/ui/`,
  server: {
    proxy: {
      // WebApi модуля — {controller}/{action} от корня модуля; /ui отдаёт dev-сервер.
      [`^${modulePath}/(?!ui/)`]: moduleOrigin,
    },
  },
});
