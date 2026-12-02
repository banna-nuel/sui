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

export function LoginPage() {
  const { login } = useAuth();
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
    const validation = validateCredentials(email, password, false);
    setErrors(validation);
    setFormError(undefined);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setBusy(true);
    try {
      await login(email.trim(), password);
      navigate(returnTo, { replace: true });
    } catch (error) {
      setErrors(error instanceof ApiError ? error.fieldErrors : {});
      setFormError(errorMessage(error));
    } finally {
      setBusy(false);
    }
  };

  const registerLink = returnTo === '/panel' ? '/registro' : `/registro?volver=${encodeURIComponent(returnTo)}`;

  return (
    <AuthLayout
      title="Hola de nuevo"
      subtitle="Inicia sesión para ver tu PC y emparejar tu celular."
      footer={
        <>
          ¿No tienes cuenta?{' '}
          <Link to={registerLink} className="sui-focus rounded text-sui-lime-300 underline decoration-sui-lime-300/60 underline-offset-4 hover:decoration-sui-lime-300">
            Crear cuenta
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
          autoComplete="current-password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          error={errors.password}
        />
        <FormError message={formError} />
        <Button type="submit" loading={busy} className="mt-2 w-full">
          Iniciar sesión
        </Button>
      </form>
    </AuthLayout>
  );
}
