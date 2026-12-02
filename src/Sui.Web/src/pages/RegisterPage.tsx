import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { ApiError, errorMessage } from '../api/errors';
import { useAuth } from '../auth/AuthProvider';
import { Button } from '../components/Button';
import { TextField } from '../components/Input';
import { safeReturnPath } from '../lib/format';
import { AuthLayout, FormError, validateCredentials } from './AuthLayout';
import type { CredentialErrors } from './AuthLayout';

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const returnTo = safeReturnPath(params.get('volver'));
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<CredentialErrors>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const validation = validateCredentials(email, password, true);
    setErrors(validation);
    setFormError(undefined);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setBusy(true);
    try {
      await register(email.trim(), password);
      navigate(returnTo, { replace: true });
    } catch (error) {
      setErrors(error instanceof ApiError ? error.fieldErrors : {});
      setFormError(errorMessage(error));
    } finally {
      setBusy(false);
    }
  };

  const loginLink = returnTo === '/panel' ? '/login' : `/login?volver=${encodeURIComponent(returnTo)}`;

  return (
    <AuthLayout
      title="Crea tu cuenta"
      subtitle="Una cuenta para tu PC y tu celular."
      footer={
        <>
          ¿Ya tienes cuenta?{' '}
          <Link to={loginLink} className="sui-focus rounded text-sui-lime-300 underline decoration-sui-lime-300/60 underline-offset-4 hover:decoration-sui-lime-300">
            Inicia sesión
          </Link>
        </>
      }
    >
      <form onSubmit={submit} noValidate className="flex flex-col gap-4">
        <TextField
          label="Email"
          type="email"
          autoComplete="email"
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          error={errors.email}
        />
        <TextField
          label="Contraseña"
          type="password"
          autoComplete="new-password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          error={errors.password}
        />
        {!errors.password && <p className="-mt-2 text-xs text-sui-text-muted">Mínimo 10 caracteres.</p>}
        <FormError message={formError} />
        <Button type="submit" loading={busy} className="mt-2 w-full">
          Crear cuenta
        </Button>
      </form>
    </AuthLayout>
  );
}
