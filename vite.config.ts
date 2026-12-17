import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { VitePWA } from 'vite-plugin-pwa'
import fs from 'fs'
import path from 'path'

// https://vite.dev/config/
const key = path.resolve(__dirname, '.certs/key.pem')
const cert = path.resolve(__dirname, '.certs/cert.pem')

export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
    VitePWA({
      registerType: 'autoUpdate',
      manifest: {
        name: "Fast-Chat",
        short_name: "Fast-Chat",
        start_url: "/",
        display: "standalone",
        theme_color: "#1f2937",
        background_color: "#ffffff",
        icons: [
          {
            src: "/icon-192.png",
            sizes: "192x192",
            type: "image/png"
          },
          {
            src: "/icon-512.png",
            sizes: "512x512",
            type: "image/png"
          }
        ]
      }
    }),
  ],

  base: "/",

  server: {
    https: fs.existsSync(key) && fs.existsSync(cert)
      ? { key: fs.readFileSync(key), cert: fs.readFileSync(cert) }
      : undefined,
    strictPort: true,
    port: 5173,
  }//https
})
