import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Geliştirme sırasında (npm run dev) "/api" ile başlayan istekleri
// Docker'daki API'ye (localhost:5080) yönlendir.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
    },
  },
});
