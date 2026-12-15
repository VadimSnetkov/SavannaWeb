import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: { '/api/auth': 'http://localhost:5051', '/api/saves': 'http://localhost:5052', '/api/games': 'http://localhost:5050' },
  },
});
