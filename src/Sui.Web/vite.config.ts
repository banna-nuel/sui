import { fileURLToPath } from 'node:url';
import { defineConfig, searchForWorkspaceRoot } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

// Dirección de Sui.Api en desarrollo (perfil "https" de src/Sui.Api/Properties/launchSettings.json).
// Las pruebas de punta a punta la cambian con la variable SUI_API_URL.
const apiTarget = process.env.SUI_API_URL ?? 'https://localhost:7120';

// El logo tiene un único origen, assets/brand (fuera de src/Sui.Web): el servidor de desarrollo
// necesita permiso explícito para leerlo.
const brandFolder = fileURLToPath(new URL('../../assets/brand', import.meta.url));

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    strictPort: true,
    fs: { allow: [searchForWorkspaceRoot(process.cwd()), brandFolder] },
    // Vite reenvía /api y /hubs a la API. Así, en desarrollo, el navegador ve un solo origen
    // y la cookie del refresh token funciona sin configuración extra.
    // secure: false porque Node no confía en el certificado de desarrollo de ASP.NET Core.
    proxy: {
      '/api': { target: apiTarget, secure: false },
      '/hubs': { target: apiTarget, secure: false, ws: true },
    },
  },
});
