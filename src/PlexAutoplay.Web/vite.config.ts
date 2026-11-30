import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { resolve, dirname } from 'path'
import { fileURLToPath } from 'url'
import type { Plugin, IndexHtmlTransformContext } from 'vite'

const __dirname = dirname(fileURLToPath(import.meta.url))

// Vite plugin to inject CSP nonce into index.html
function cspNoncePlugin(): Plugin {
  return {
    name: 'csp-nonce',
    transformIndexHtml: {
      order: 'post',
      async handler(html: string, ctx: IndexHtmlTransformContext) {
        // In development, use a placeholder that will be replaced at runtime
        // In production, the backend should inject the actual nonce
        const nonce = ctx.server
          ? '__DEV_CSP_NONCE_PLACEHOLDER__'
          : '__CSP_NONCE_PLACEHOLDER__'

        return html.replace('__CSP_NONCE_PLACEHOLDER__', nonce).replace('<%= cspNonce %>', nonce)
      },
    },
  }
}

export default defineConfig({
  plugins: [vue(), cspNoncePlugin()],
  resolve: {
    alias: {
      '@': resolve(__dirname, 'src'),
    },
  },
  build: {
    outDir: 'dist',
    emptyOutDir: true,
    manifest: true,
    rollupOptions: {
      output: {
        manualChunks(id) {
          if (id.includes('node_modules')) {
            if (id.includes('vue') || id.includes('vue-router') || id.includes('pinia') || id.includes('vue-i18n')) {
              return 'vendor'
            }
          }
        },
      },
    },
  },
  server: {
    port: parseInt(process.env.WEB_PORT || '5173'),
    proxy: {
      '/api': {
        target: 'http://127.0.0.1:8080',
        changeOrigin: true,
      },
    },
  },
})