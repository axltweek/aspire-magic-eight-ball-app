import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const apiTarget = process.env.APISERVICE_HTTPS || process.env.APISERVICE_HTTP

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: apiTarget
      ? { '/api': { target: apiTarget, changeOrigin: true, secure: false, rewrite: p => p.replace(/^\/api/, '') } }
      : undefined,
  },
});