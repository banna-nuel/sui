// =====================================================================================
//  HERRAMIENTA SOLO PARA DESARROLLO. No es el agente real de Sui (llega en la Fase 3)
//  y no forma parte del producto.
// =====================================================================================
//
// Simula un PC: lo registra en la API, imprime la URL para vincularlo, espera a que lo
// vinculen desde la web y se conecta al hub /hubs/presence como ese PC, de modo que el
// dashboard lo muestre "En línea". Al salir (Ctrl+C) el PC pasa a "Sin conexión".
//
// Uso (con API + Web arrancadas, por ejemplo con F5 en Visual Studio):
//   node tools/dev/simulate-pc.mjs
//   node tools/dev/simulate-pc.mjs --web http://localhost:5173 --name "PC simulado"
//
// Habla con la API a través del proxy de Vite (la dirección de la web), así no necesita
// certificados. No usa dependencias: implementa lo mínimo del protocolo JSON de SignalR.

import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const RECORD_SEPARATOR = '\u001e';

/** Registra un PC nuevo (como hace el agente en su primer arranque). */
export async function registerPc(webUrl, name) {
  return postJson(webUrl, '/api/devices/register', { name });
}

/**
 * Se conecta al hub de presencia con un token de acceso (de PC o de celular).
 * Resuelve { status: 'online', close } si el servidor acepta la conexión, o
 * { status: 'rejected' } si la cierra (por ejemplo, un PC que todavía no está vinculado).
 */
export function connectToPresenceHub(webUrl, accessToken, onEvent = () => {}) {
  return new Promise((resolve) => {
    const url = new URL('/hubs/presence', webUrl);
    url.protocol = url.protocol === 'https:' ? 'wss:' : 'ws:';
    url.searchParams.set('access_token', accessToken);

    const socket = new WebSocket(url);
    let accepted = false;
    let keepAlive;

    const send = (message) => socket.send(JSON.stringify(message) + RECORD_SEPARATOR);
    const close = () =>
      new Promise((done) => {
        if (socket.readyState === WebSocket.CLOSED) {
          done();
          return;
        }
        socket.addEventListener('close', () => done(), { once: true });
        socket.close();
      });

    socket.addEventListener('open', () => send({ protocol: 'json', version: 1 }));

    socket.addEventListener('message', (event) => {
      for (const frame of String(event.data).split(RECORD_SEPARATOR).filter(Boolean)) {
        const message = JSON.parse(frame);

        if (message.type === undefined) {
          // Respuesta al saludo. El servidor atiende invocaciones solo después de aceptar la
          // conexión: si esta recibe respuesta (aunque sea "no existe"), el PC quedó en línea.
          send({ type: 1, invocationId: 'ready', target: '__ready__', arguments: [] });
        } else if (message.type === 3 && message.invocationId === 'ready') {
          accepted = true;
          keepAlive = setInterval(() => send({ type: 6 }), 10_000);
          resolve({ status: 'online', close });
        } else if (message.type === 1) {
          onEvent(message.target, message.arguments?.[0]);
        } else if (message.type === 7) {
          socket.close();
        }
      }
    });

    socket.addEventListener('close', () => {
      clearInterval(keepAlive);
      if (!accepted) {
        resolve({ status: 'rejected' });
      }
    });
  });
}

/**
 * Registra un PC simulado. Devuelve la URL de vinculación, una función que espera a que lo
 * vinculen y lo pone en línea, y otra para desconectarlo.
 */
export async function startSimulatedPc({ webUrl, name, onEvent, timeoutMs = 120_000 }) {
  const registration = await registerPc(webUrl, name);
  let connection;

  return {
    registration,
    claimUrl: registration.claimUrl,

    async waitUntilOnline() {
      const deadline = Date.now() + timeoutMs;
      while (Date.now() < deadline) {
        const { accessToken } = await postJson(webUrl, '/api/devices/token', {
          deviceId: registration.deviceId,
          deviceSecret: registration.deviceSecret,
        });
        const result = await connectToPresenceHub(webUrl, accessToken, onEvent);
        if (result.status === 'online') {
          connection = result;
          return;
        }
        await delay(1_500);
      }
      throw new Error('Nadie vinculó el PC simulado a tiempo.');
    },

    async stop() {
      await connection?.close();
      connection = undefined;
    },
  };
}

async function postJson(webUrl, path, body) {
  const response = await fetch(new URL(path, webUrl), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!response.ok) {
    throw new Error(`${path} respondió ${response.status}. ¿Están arrancadas la API y la web?`);
  }
  return response.json();
}

const delay = (ms) => new Promise((done) => setTimeout(done, ms));

async function main() {
  const args = process.argv.slice(2);
  const option = (name, fallback) => {
    const index = args.indexOf(name);
    return index >= 0 && args[index + 1] ? args[index + 1] : fallback;
  };

  const webUrl = option('--web', 'http://localhost:5173');
  const name = option('--name', 'PC simulado');

  console.log(`[PC simulado] Registrando "${name}" en ${webUrl} ...`);
  const pc = await startSimulatedPc({
    webUrl,
    name,
    onEvent: (event, data) => console.log(`[PC simulado] Evento ${event}: ${JSON.stringify(data)}`),
  });

  console.log('[PC simulado] Abre esta dirección en el navegador (con tu sesión iniciada) y pulsa "Vincular este PC":');
  console.log(`\n  ${pc.claimUrl}\n`);
  console.log('[PC simulado] Esperando a que lo vincules ...');

  await pc.waitUntilOnline();
  console.log('[PC simulado] En línea. Pulsa Ctrl+C para desconectarlo.');

  process.on('SIGINT', async () => {
    await pc.stop();
    console.log('\n[PC simulado] Desconectado: el dashboard lo mostrará "Sin conexión".');
    process.exit(0);
  });
}

// Solo arranca el modo de consola si se ejecuta directamente (no al importarlo desde las pruebas).
const isCli = process.argv[1] && fileURLToPath(import.meta.url) === resolve(process.argv[1]);
if (isCli) {
  main().catch((error) => {
    console.error(`[PC simulado] ${error.message}`);
    process.exit(1);
  });
}
