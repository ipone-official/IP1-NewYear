import { defineConfig, loadEnv } from 'vite'
import vue from '@vitejs/plugin-vue'
import vuetify from 'vite-plugin-vuetify'
import { VitePWA } from 'vite-plugin-pwa'
import { fileURLToPath, URL } from 'node:url'

// dev: เปิดที่ http://localhost:5173 แล้ว proxy /api และ /hubs ไป backend
// VITE_BASE = โฟลเดอร์ที่ติดตั้งบน IIS (.env.production = /ApiNewYear/) ทดสอบกับ API เครื่องตัวเอง: npm run build:local
export default defineConfig(({ mode }) => ({
  base: loadEnv(mode, process.cwd(), '').VITE_BASE || '/',
  plugins: [
    vue(),
    vuetify({ autoImport: true }),
    // ติดตั้งเป็นแอปบนหน้าจอโฮมได้ และเปิดหน้าเว็บได้แม้เน็ตหน้างานไม่ดี (ข้อมูล /api ไม่เก็บใน cache)
    VitePWA({
      registerType: 'autoUpdate',
      injectRegister: 'auto',
      manifest: {
        name: 'งานปีใหม่ I.P. One',
        short_name: 'ปีใหม่ IP1',
        description: 'บัตรเข้างานและผลรางวัลงานปีใหม่',
        lang: 'th',
        start_url: 'me',
        display: 'standalone',
        background_color: '#f6f9fd',
        theme_color: '#1e7be6',
        icons: [
          { src: 'icons/icon-192.png', sizes: '192x192', type: 'image/png' },
          { src: 'icons/icon-512.png', sizes: '512x512', type: 'image/png' },
          { src: 'icons/maskable-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' }
        ]
      },
      workbox: {
        globPatterns: ['**/*.{js,css,html,woff2,png,svg}'],
        maximumFileSizeToCacheInBytes: 4 * 1024 * 1024,
        navigateFallback: 'index.html',
        navigateFallbackDenylist: [/\/api\//, /\/hubs\//, /\/scalar\//, /\/openapi\//],
        cleanupOutdatedCaches: true
      }
    })
  ],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: {
    host: true,
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5000',
      '/hubs': { target: 'http://localhost:5000', ws: true }
    }
  },
  build: {
    outDir: '../backend/src/NewYear.Api/wwwroot',
    emptyOutDir: true,
    chunkSizeWarningLimit: 1500
  }
}))
