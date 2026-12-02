// Peso de la web por ruta: compila con manifiesto y suma, para cada página, el JavaScript que
// descarga (entrada + fragmento de la página + sus importaciones estáticas). Además comprueba que
// las páginas públicas no arrastren SignalR ni el generador de QR.
//
//   npm run bundle:report
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { gzipSync } from 'node:zlib';
import { build } from 'vite';

const root = fileURLToPath(new URL('..', import.meta.url));
const dist = join(root, 'dist');

await build({ root, logLevel: 'warn', build: { manifest: true } });
const manifest = JSON.parse(readFileSync(join(dist, '.vite', 'manifest.json'), 'utf8'));

// Cadenas que sobreviven a la minificación y delatan cada librería.
const MARKERS = {
  signalr: "Cannot start a HubConnection that is not in the 'Disconnected' state.",
  qrcode: 'The amount of data is too big to be stored in a QR Code',
};

const ROUTES = [
  ['/ (Inicio)', 'src/pages/HomePage.tsx'],
  ['/seguridad', 'src/pages/SecurityPage.tsx'],
  ['/ayuda', 'src/pages/HelpPage.tsx'],
  ['/login', 'src/pages/LoginPage.tsx'],
  ['/registro', 'src/pages/RegisterPage.tsx'],
  ['/vincular', 'src/pages/ClaimPage.tsx'],
  ['/panel', ['src/panel/PanelLayout.tsx', 'src/panel/OverviewPage.tsx']],
  ['/panel/actividad', ['src/panel/PanelLayout.tsx', 'src/panel/ActivityPage.tsx']],
];

const entryKey = Object.keys(manifest).find((key) => manifest[key].isEntry);

/** Fragmentos que se descargan al cargar estos módulos: ellos y sus importaciones estáticas. */
function closure(keys) {
  const seen = new Set();
  const visit = (key) => {
    if (seen.has(key) || !manifest[key]) {
      return;
    }
    seen.add(key);
    for (const child of manifest[key].imports ?? []) {
      visit(child);
    }
  };
  keys.forEach(visit);
  return [...seen].map((key) => manifest[key].file).filter((file) => file.endsWith('.js'));
}

const contents = new Map();
const read = (file) => {
  if (!contents.has(file)) {
    contents.set(file, readFileSync(join(dist, file)));
  }
  return contents.get(file);
};

const kb = (bytes) => (bytes / 1024).toFixed(1).padStart(7);

console.log('Ruta                    JS (kB)   gzip (kB)   SignalR   QR');
let publicLeak = false;
for (const [route, modules] of ROUTES) {
  const files = closure([entryKey, ...[modules].flat()]);
  const buffers = files.map(read);
  const raw = buffers.reduce((sum, buffer) => sum + buffer.length, 0);
  const gzip = buffers.reduce((sum, buffer) => sum + gzipSync(buffer, { level: 9 }).length, 0);
  const text = buffers.map((buffer) => buffer.toString('utf8')).join('\n');
  const hasSignalR = text.includes(MARKERS.signalr);
  const hasQr = text.includes(MARKERS.qrcode);
  if (!route.startsWith('/panel') && route !== '/vincular' && (hasSignalR || hasQr)) {
    publicLeak = true;
  }
  console.log(`${route.padEnd(22)} ${kb(raw)}   ${kb(gzip)}     ${hasSignalR ? 'sí' : 'no'}       ${hasQr ? 'sí' : 'no'}`);
}

const total = Object.values(manifest)
  .map((chunk) => chunk.file)
  .filter((file, index, all) => file.endsWith('.js') && all.indexOf(file) === index)
  .reduce((sum, file) => sum + read(file).length, 0);
console.log(`\nTodo el JavaScript (todas las rutas): ${kb(total).trim()} kB`);

if (publicLeak) {
  console.error('Una página pública descarga SignalR o el generador de QR.');
  process.exit(1);
}
