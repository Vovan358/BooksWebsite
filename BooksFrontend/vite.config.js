import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { execFileSync } from 'node:child_process'
import { Agent } from 'node:https'
import process from 'node:process'

// Trust only public localhost certificates already trusted by the Windows user.
function devAgent() {
  if (process.platform !== 'win32') return undefined
  const certificate = execFileSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', `
    $store = [System.Security.Cryptography.X509Certificates.X509Store]::new('Root','CurrentUser')
    $store.Open('ReadOnly')
    $store.Certificates |
      Where-Object { $_.Subject -eq 'CN=localhost' -and $_.NotAfter -gt (Get-Date) -and
        $_.Extensions.Oid.Value -contains '1.3.6.1.4.1.311.84.1.1' } |
      Sort-Object NotBefore -Descending | Select-Object -First 1 |
      ForEach-Object { [Convert]::ToBase64String($_.RawData) }
  `], { encoding: 'utf8', windowsHide: true })
  if (!certificate.trim()) return undefined
  return new Agent({ ca: `-----BEGIN CERTIFICATE-----\n${certificate.trim()}\n-----END CERTIFICATE-----` })
}

// https://vite.dev/config/
export default defineConfig(({ command }) => {
  const agent = command === 'serve' ? devAgent() : undefined
  const gateway = { target: 'https://localhost:7443', changeOrigin: true, secure: true, agent }
  return {
    plugins: [react()],
    build: { rollupOptions: { input: ['index.html', 'status.html'] } },
    server: { proxy: { '/api/': gateway, '/images/': gateway } },
  }
})
