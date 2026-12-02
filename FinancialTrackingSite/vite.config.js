import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { fileURLToPath, URL } from 'node:url'
import fs from 'node:fs'
import path from 'node:path'
import child_process from 'node:child_process'
import { env } from 'node:process'

// The dev server runs on HTTPS with the ASP.NET dev certificate, and proxies /api to the API so the
// site and API share an origin (the auth cookie is SameSite=Strict and Secure).
function devCertificate() {
  const baseFolder = env.APPDATA
    ? path.join(env.APPDATA, 'ASP.NET', 'https')
    : path.join(env.HOME ?? '', '.aspnet', 'https')
  const certFile = path.join(baseFolder, 'financialtrackingsite.pem')
  const keyFile = path.join(baseFolder, 'financialtrackingsite.key')

  if (!fs.existsSync(certFile) || !fs.existsSync(keyFile)) {
    fs.mkdirSync(baseFolder, { recursive: true })
    const result = child_process.spawnSync(
      'dotnet',
      ['dev-certs', 'https', '--export-path', certFile, '--format', 'Pem', '--no-password'],
      { stdio: 'inherit' })
    if (result.status !== 0) throw new Error('Could not export the ASP.NET dev certificate.')
  }
  return { cert: fs.readFileSync(certFile), key: fs.readFileSync(keyFile) }
}

export default defineConfig(({ command }) => ({
  plugins: [vue()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) }
  },
  build: {
    outDir: '../FinancialTrackingAPI/wwwroot',
    emptyOutDir: true
  },
  server: command === 'serve'
    ? {
        port: 5173,
        strictPort: true,
        https: devCertificate(),
        proxy: {
          '/api': {
            target: env.API_URL ?? 'https://localhost:7279',
            secure: false
          }
        }
      }
    : undefined
}))
