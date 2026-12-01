import { describe, expect, it } from 'vitest';
import { ApiError, describeError, NETWORK_ERROR_MESSAGE, toApiError, unwrap } from './errors';

describe('describeError', () => {
  it.each([
    ['rate_limited', 429, 'Hiciste muchos intentos seguidos. Espera un minuto y vuelve a probar.'],
    ['auth.email_taken', 409, 'Ya existe una cuenta con ese email. Inicia sesión.'],
    ['auth.invalid_credentials', 401, 'El email o la contraseña no coinciden.'],
    ['pairing.invalid_code', 400, 'El código no es válido o ya venció.'],
    ['device.paused', 409, 'El agente está en pausa. Reanúdalo para obtener un código.'],
    ['device.claim_token_expired', 400, 'Este enlace para vincular venció. Vuelve a abrirlo desde el PC.'],
    ['device.already_claimed', 409, 'Este enlace ya se usó: el PC ya está vinculado.'],
  ])('traduce %s a un mensaje en español', (code, status, expected) => {
    expect(describeError(code, status)).toBe(expected);
  });

  it('sin código conocido, decide por el estado HTTP y nunca muestra texto técnico', () => {
    expect(describeError(undefined, 0)).toBe(NETWORK_ERROR_MESSAGE);
    expect(describeError('codigo.desconocido', 429)).toMatch(/muchos intentos/);
    expect(describeError(undefined, 500)).toBe('Algo salió mal de nuestro lado. Inténtalo de nuevo en un momento.');
    expect(describeError(undefined, 404)).toBe('No se pudo completar la acción. Inténtalo de nuevo.');
  });
});

describe('toApiError', () => {
  it('toma el code y el primer error de cada campo', () => {
    const error = toApiError(
      { code: 'validation_failed', errors: { email: ['El email no es válido.', 'otro'], password: ['Muy corta.'] } },
      400,
    );

    expect(error).toBeInstanceOf(ApiError);
    expect(error.code).toBe('validation_failed');
    expect(error.message).toBe('Revisa los datos marcados.');
    expect(error.fieldErrors).toEqual({ email: 'El email no es válido.', password: 'Muy corta.' });
  });

  it('tolera cuerpos vacíos o raros', () => {
    expect(toApiError(undefined, 500).fieldErrors).toEqual({});
    expect(toApiError('texto', 400).code).toBeUndefined();
  });
});

describe('unwrap', () => {
  it('devuelve los datos si la respuesta fue correcta', async () => {
    const data = await unwrap(Promise.resolve({ data: { ok: true }, response: new Response(null, { status: 200 }) }));
    expect(data).toEqual({ ok: true });
  });

  it('lanza un ApiError con el mensaje en español', async () => {
    const call = Promise.resolve({ error: { code: 'pairing.invalid_code' }, response: new Response(null, { status: 400 }) });
    await expect(unwrap(call)).rejects.toMatchObject({ status: 400, code: 'pairing.invalid_code', message: 'El código no es válido o ya venció.' });
  });

  it('un fallo de red se explica como falta de conexión', async () => {
    await expect(unwrap(Promise.reject(new TypeError('fetch failed')))).rejects.toMatchObject({ status: 0, message: NETWORK_ERROR_MESSAGE });
  });
});
