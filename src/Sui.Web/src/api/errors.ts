/**
 * Errores de la API traducidos a mensajes en español para la persona.
 * La API responde ProblemDetails con un "code" estable (Sui.Shared/Errors/ErrorCodes.cs);
 * aquí se decide qué mostrar según ese código, nunca el texto técnico crudo.
 */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string | undefined;
  readonly fieldErrors: Record<string, string>;

  constructor(message: string, status: number, code?: string, fieldErrors: Record<string, string> = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
  }
}

const MESSAGES: Record<string, string> = {
  rate_limited: 'Hiciste muchos intentos seguidos. Espera un minuto y vuelve a probar.',
  validation_failed: 'Revisa los datos marcados.',
  'auth.email_taken': 'Ya existe una cuenta con ese email. Inicia sesión.',
  'auth.invalid_credentials': 'El email o la contraseña no coinciden.',
  'auth.invalid_refresh_token': 'Tu sesión terminó. Vuelve a iniciar sesión.',
  'auth.session_revoked': 'Tu sesión terminó. Vuelve a iniciar sesión.',
  'device.invalid_claim_token': 'Este enlace para vincular no es válido.',
  'device.claim_token_expired': 'Este enlace para vincular venció. Vuelve a abrirlo desde el PC.',
  'device.already_claimed': 'Este enlace ya se usó: el PC ya está vinculado.',
  'device.not_found': 'No encontramos ese PC.',
  'device.not_active': 'El PC todavía no está listo.',
  'device.paused': 'El agente está en pausa. Reanúdalo para obtener un código.',
  'pairing.invalid_code': 'El código no es válido o ya venció.',
  'pairing.too_many_attempts': 'Demasiados intentos fallidos. Espera unos minutos.',
  'pairing.mobile_only': 'El código se canjea desde la app de Sui en el celular.',
  'link.not_found': 'Ese celular ya no está conectado.',
};

export const NETWORK_ERROR_MESSAGE = 'No hay conexión con Sui. Revisa tu red e inténtalo de nuevo.';

export function describeError(code: string | undefined, status: number): string {
  if (code && MESSAGES[code]) {
    return MESSAGES[code];
  }

  if (status === 0) {
    return NETWORK_ERROR_MESSAGE;
  }

  if (status === 429) {
    return MESSAGES.rate_limited;
  }

  if (status >= 500) {
    return 'Algo salió mal de nuestro lado. Inténtalo de nuevo en un momento.';
  }

  return 'No se pudo completar la acción. Inténtalo de nuevo.';
}

interface ProblemDetails {
  code?: unknown;
  errors?: unknown;
}

/** Convierte el cuerpo de error (ProblemDetails) y el estado HTTP en un ApiError. */
export function toApiError(problem: unknown, status: number): ApiError {
  const details = (typeof problem === 'object' && problem !== null ? problem : {}) as ProblemDetails;
  const code = typeof details.code === 'string' ? details.code : undefined;
  return new ApiError(describeError(code, status), status, code, readFieldErrors(details.errors));
}

/** Errores por campo: la API ya los envía en español; se toma el primero de cada campo. */
function readFieldErrors(errors: unknown): Record<string, string> {
  if (typeof errors !== 'object' || errors === null) {
    return {};
  }

  const result: Record<string, string> = {};
  for (const [field, messages] of Object.entries(errors as Record<string, unknown>)) {
    if (Array.isArray(messages) && typeof messages[0] === 'string') {
      result[field] = messages[0];
    }
  }

  return result;
}

interface FetchResult<T> {
  data?: T;
  error?: unknown;
  response: Response;
}

/** Devuelve los datos de una llamada de openapi-fetch o lanza un ApiError comprensible. */
export async function unwrap<T>(call: Promise<FetchResult<T>>): Promise<T> {
  let result: FetchResult<T>;
  try {
    result = await call;
  } catch {
    throw new ApiError(NETWORK_ERROR_MESSAGE, 0);
  }

  if (!result.response.ok) {
    throw toApiError(result.error, result.response.status);
  }

  return result.data as T;
}

export function errorMessage(error: unknown): string {
  return error instanceof ApiError ? error.message : describeError(undefined, 500);
}
