import { execFileSync, spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, readdirSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { API_URL } from './servers';

const AGENT_PROJECT = fileURLToPath(new URL('../../Sui.Agent/Sui.Agent.csproj', import.meta.url));
const AGENT_EXE = fileURLToPath(new URL('../../Sui.Agent/bin/Debug/net11.0-windows/Sui.Agent.exe', import.meta.url));

export interface RealAgent {
  /** Espera la página de vinculación (claim-url.txt); con previous, una distinta de esa. */
  waitForClaimUrl(previous?: string): Promise<string>;
  /** Espera a que el log del agente contenga el texto al menos esas veces. */
  waitForLog(text: string, occurrences?: number): Promise<void>;
  log(): string;
  /** Cierra el agente (como apagar el PC). Se puede llamar más de una vez. */
  stop(): Promise<void>;
  /** Cierra el agente y borra su carpeta temporal. */
  dispose(): Promise<void>;
}

/**
 * El agente real de Sui, compilado y lanzado con su propia carpeta de datos (nunca la del
 * usuario), sin navegador: escribe la página de vinculación en claim-url.txt.
 * Habla directamente con la API de las pruebas.
 */
export async function startAgent(deviceName: string): Promise<RealAgent> {
  // La API de las pruebas ya está compilada y corriendo: esto solo compila el agente si cambió.
  execFileSync('dotnet', ['build', AGENT_PROJECT, '--nologo', '-v', 'q'], { stdio: 'inherit' });

  const dataDir = mkdtempSync(join(tmpdir(), 'sui-e2e-agent-'));
  const child = spawn(AGENT_EXE, [], {
    env: {
      ...process.env,
      DOTNET_ENVIRONMENT: 'Production',
      SUI_AGENT_DATA_DIR: dataDir,
      SUI_AGENT_NO_BROWSER: '1',
      Agent__ApiBaseUrl: API_URL,
      Agent__DeviceName: deviceName,
    },
    stdio: 'ignore',
    windowsHide: true,
  });
  const exited = new Promise<void>((resolve) => child.once('exit', () => resolve()));
  let running = true;

  const log = () => {
    const folder = join(dataDir, 'logs');
    if (!existsSync(folder)) {
      return '';
    }

    return readdirSync(folder)
      .filter((file) => file.startsWith('agent-') && file.endsWith('.log'))
      .sort()
      .map((file) => readFileSync(join(folder, file), 'utf8'))
      .join('');
  };

  const stop = async () => {
    if (running) {
      running = false;
      child.kill();
      await exited;
    }
  };

  return {
    log,
    stop,
    async dispose() {
      await stop();
      rmSync(dataDir, { recursive: true, force: true });
    },
    async waitForClaimUrl(previous?: string) {
      const file = join(dataDir, 'claim-url.txt');
      return eventually(`página de vinculación del agente`, () => {
        const url = existsSync(file) ? readFileSync(file, 'utf8').trim() : '';
        return url && url !== previous ? url : undefined;
      });
    },
    async waitForLog(text: string, occurrences = 1) {
      await eventually(`"${text}" (${occurrences}) en el log del agente`, () =>
        log().split(text).length - 1 >= occurrences ? true : undefined,
      );
    },
  };
}

async function eventually<T>(what: string, check: () => T | undefined, timeoutMs = 90_000): Promise<T> {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const value = check();
    if (value !== undefined) {
      return value;
    }

    if (Date.now() > deadline) {
      throw new Error(`No llegó a tiempo: ${what}.`);
    }

    await new Promise((resolve) => setTimeout(resolve, 250));
  }
}
