import { useId, useState } from 'react';
import type { InputHTMLAttributes } from 'react';
import { Eye, EyeOff, TriangleAlert } from 'lucide-react';

interface TextFieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  error?: string;
}

/** Campo con etiqueta, error por campo y, si es contraseña, botón para mostrarla u ocultarla. */
export function TextField({ label, error, type = 'text', id, className = '', ...rest }: TextFieldProps) {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const errorId = `${inputId}-error`;
  const isPassword = type === 'password';
  const [visible, setVisible] = useState(false);

  return (
    <div className={`flex flex-col gap-1.5 ${className}`}>
      <label htmlFor={inputId} className="text-sm text-sui-text">
        {label}
      </label>
      <div className="relative">
        <input
          id={inputId}
          type={isPassword && visible ? 'text' : type}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? errorId : undefined}
          className={`sui-focus h-12 w-full rounded-xl border bg-sui-moss-950 px-4 text-base text-sui-text transition-colors duration-200 placeholder:text-sui-text-muted focus-visible:border-sui-lime-300 ${error ? 'border-sui-error' : 'border-sui-leaf-500'} ${isPassword ? 'pr-12' : ''}`}
          {...rest}
        />
        {isPassword && (
          <button
            type="button"
            onClick={() => setVisible((current) => !current)}
            aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'}
            aria-pressed={visible}
            className="sui-focus absolute inset-y-0 right-1 my-1 grid w-10 place-items-center rounded-lg text-sui-text-muted hover:text-sui-text"
          >
            {visible ? <EyeOff className="size-5" strokeWidth={1.75} aria-hidden /> : <Eye className="size-5" strokeWidth={1.75} aria-hidden />}
          </button>
        )}
      </div>
      {error && (
        <p id={errorId} className="flex items-center gap-1.5 text-sm text-sui-error">
          <TriangleAlert className="size-4 shrink-0" strokeWidth={1.75} aria-hidden />
          {error}
        </p>
      )}
    </div>
  );
}
