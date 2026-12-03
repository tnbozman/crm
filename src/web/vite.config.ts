import { fileURLToPath, URL } from 'node:url'
import vue from '@vitejs/plugin-vue'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [vue(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  server: {
    // IPv4 loopback: Node 22 resolves "localhost" to ::1 only, and VS Code port forwarding connects to 127.0.0.1.
    host: '127.0.0.1',
    port: 5173,
    strictPort: true,
    // Development CSP (S1-8): as the host's policy, plus what Vite's dev server needs: its HMR websocket and the
    // <style> tags it injects for CSS. Production pages come from the host with the strict policy (no inline anything).
    headers: {
      'Content-Security-Policy':
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self' ws://127.0.0.1:5173 ws://localhost:5173; object-src 'none'; base-uri 'none'; " +
        "frame-ancestors 'none'; form-action 'self'",
      'X-Content-Type-Options': 'nosniff',
      'Referrer-Policy': 'no-referrer',
    },
    // make dev / the Full stack debug compound: the host runs on its https launch profile.
    proxy: {
      '/api': {
        target: 'https://localhost:5001',
        // Development certificate, not trusted inside the container. Development only.
        secure: false,
      },
    },
  },
  build: {
    // The .NET host serves the SPA; dotnet build runs this build (S0-7, docs/environment.md §4).
    outDir: '../Crm.Host/wwwroot',
    emptyOutDir: true,
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    restoreMocks: true,
  },
})
