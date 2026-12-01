/**
 * El código de emparejamiento solo llega en claro cuando se genera: la API guarda únicamente
 * su hash. Para que recargar la pestaña muestre el mismo código, se guarda en sessionStorage
 * (solo esta pestaña) hasta que vence. Otra pestaña o ventana no lo ve y ofrece generar otro.
 */
export interface StoredPairingCode {
  deviceId: string;
  sessionId: string;
  code: string;
  qrPayload: string;
  expiresAt: string;
}

const keyFor = (deviceId: string) => `sui.pairing.${deviceId}`;

export function saveCode(code: StoredPairingCode): void {
  try {
    sessionStorage.setItem(keyFor(code.deviceId), JSON.stringify(code));
  } catch {
    // Sin almacenamiento (modo privado estricto): el código se verá hasta recargar.
  }
}

/** El código guardado, solo si corresponde a la sesión pendiente indicada y no venció. */
export function loadCode(deviceId: string, sessionId: string | undefined): StoredPairingCode | null {
  if (!sessionId) {
    return null;
  }

  try {
    const raw = sessionStorage.getItem(keyFor(deviceId));
    const stored = raw ? (JSON.parse(raw) as StoredPairingCode) : null;
    if (!stored || stored.sessionId !== sessionId || Date.parse(stored.expiresAt) <= Date.now()) {
      return null;
    }

    return stored;
  } catch {
    return null;
  }
}

export function clearCode(deviceId: string): void {
  try {
    sessionStorage.removeItem(keyFor(deviceId));
  } catch {
    // Nada que limpiar.
  }
}
