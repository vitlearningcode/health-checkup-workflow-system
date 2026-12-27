import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5235',
        changeOrigin: true,
      },
    },
  },
  build: {
    rolldownOptions: {
      output: {
        manualChunks(id: string) {
          const normalized = id.replaceAll('\\', '/')
          if (!normalized.includes('/node_modules/')) {
            return undefined
          }

          if (
            normalized.includes('/node_modules/react/') ||
            normalized.includes('/node_modules/react-dom/') ||
            normalized.includes('/node_modules/react-router/') ||
            normalized.includes('/node_modules/react-router-dom/') ||
            normalized.includes('/node_modules/scheduler/')
          ) {
            return 'react-vendor'
          }

          if (normalized.includes('/node_modules/@tanstack/')) {
            return 'query-vendor'
          }

          if (
            normalized.includes('/node_modules/react-hook-form/') ||
            normalized.includes('/node_modules/zod/') ||
            normalized.includes('/node_modules/@hookform/')
          ) {
            return 'form-vendor'
          }

          if (normalized.includes('/node_modules/lucide-react/')) {
            return 'ui-icons'
          }

          if (normalized.includes('/node_modules/axios/')) {
            return 'http-vendor'
          }

          return undefined
        },
      },
    },
  },
})
