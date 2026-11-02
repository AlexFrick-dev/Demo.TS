import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Путь модуля DCA — из /host лаунчера (http://localhost:61777/Demo/DCA).
// При смене пути в /host SPA пересобирается.
const dcaOrigin = 'http://localhost:61777';
const dcaPath = '/Demo/DCA';

export default defineConfig({
  plugins: [react()],
  // Абсолютный base: ресурсы грузятся верно с любого клиентского маршрута.
  // В коде доступен как import.meta.env.BASE_URL (basename роутера).
  base: `${dcaPath}/ui/`,
  server: {
    proxy: {
      // WebApi модуля — {controller}/{action} от корня модуля; /ui отдаёт dev-сервер.
      [`^${dcaPath}/(?!ui/)`]: dcaOrigin,
    },
  },
});
