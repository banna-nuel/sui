import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Dirección de Sui.Api en desarrollo (perfil "https" de src/Sui.Api/Properties/launchSettings.json).
// Si cambias ese puerto, cámbialo también aquí.
const apiTarget = 'https://localhost:7120';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    // Vite reenvía /api y /hubs a la API. Así, en desarrollo, el navegador ve un solo origen.
    // secure: false porque Node no confía en el certificado de desarrollo de ASP.NET Core.
    proxy: {
      '/api': { target: apiTarget, secure: false },
      '/hubs': { target: apiTarget, secure: false, ws: true },
    },
  },
});
