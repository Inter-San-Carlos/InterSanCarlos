import basicSsl from '@vitejs/plugin-basic-ssl'
import react from '@vitejs/plugin-react'
import tsconfigPaths from 'vite-tsconfig-paths'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tsconfigPaths(), basicSsl()],
  server: {
    https: {},
    proxy: {
      '/api': {
        target: 'https://localhost:7124',
        // OAuth middleware must build provider callbacks with the API origin.
        changeOrigin: true,
        secure: false,
      },
    },
  },
  preview: {
    host: 'localhost',
    port: 4173,
    strictPort: true,
  },
})
