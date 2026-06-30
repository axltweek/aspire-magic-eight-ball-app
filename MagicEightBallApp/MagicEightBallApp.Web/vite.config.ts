import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const apiTarget = process.env.APISERVICE_HTTPS || process.env.APISERVICE_HTTP

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Vite ignores the PORT env var by default; Aspire injects it (env: "PORT")
    // so the dev server must listen exactly there or Aspire's proxy can't reach it.
    port: Number(process.env.PORT) || 5173,
    strictPort: true,
    // No rewrite: forward /api/* as-is. The API uses UsePathBase("/api"),
    // so it expects the /api prefix (matches the gateway's behaviour).
    proxy: apiTarget
      ? { '/api': { target: apiTarget, changeOrigin: true, secure: false } }
      : undefined,
  },
});