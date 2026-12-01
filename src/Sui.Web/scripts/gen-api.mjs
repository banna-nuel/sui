// Descarga el documento OpenAPI de la API local y regenera los tipos TypeScript.
//
//   npm run gen:api                 usa http://localhost:5025/openapi/v1.json
//   npm run gen:api -- <url>        otra dirección
//
// Requiere Sui.Api arrancada en desarrollo con el perfil "http" (OpenAPI solo existe en desarrollo).
// Salidas versionadas: openapi/sui-api.json y src/api/schema.d.ts.
import { execSync } from 'node:child_process';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const webRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const url = process.argv[2] ?? 'http://localhost:5025/openapi/v1.json';

let response;
try {
  response = await fetch(url, { redirect: 'manual' });
} catch {
  fail(`No se pudo conectar con ${url}. Arranca Sui.Api con el perfil "http" y vuelve a intentarlo.`);
}

if (response.status >= 300 && response.status < 400) {
  fail('La API redirigió a HTTPS. Arranca Sui.Api con el perfil "http" (no el "https") y vuelve a intentarlo.');
}

if (!response.ok) {
  fail(`La API respondió ${response.status} en ${url}.`);
}

const document = JSON.parse(await response.text());
mkdirSync(join(webRoot, 'openapi'), { recursive: true });
writeFileSync(join(webRoot, 'openapi', 'sui-api.json'), `${JSON.stringify(document, null, 2)}\n`);

// TypeScript 7 ya no expone la API de compilador que usa openapi-typescript, así que el generador
// se ejecuta con TypeScript 5 en un entorno aparte (versiones fijas). El proyecto sigue con TS 7.
execSync(
  'npx --yes -p typescript@5.9.3 -p openapi-typescript@7.13.0 openapi-typescript openapi/sui-api.json -o src/api/schema.d.ts',
  { cwd: webRoot, stdio: 'inherit' },
);

function fail(message) {
  console.error(message);
  process.exit(1);
}
