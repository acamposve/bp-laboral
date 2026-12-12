import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router";

import { ApiError, register } from "../api/session";
import { Banner } from "../components/Status";
import { PasswordField, TextField } from "../components/forms/Fields";
import { useSession } from "../session/SessionContext";

/**
 * Trial self-registration. It asks for the same three values as the server command (email, password,
 * confirmation); the browser only checks presence and that both passwords match, and the password
 * policy, the email format and the uniqueness are decided by the server. A `201` issues a session,
 * exactly like sign-in, so the flow ends on the dashboard.
 */
export function RegisterPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [repeat, setRepeat] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const navigate = useNavigate();
  const { session, refresh } = useSession();

  useEffect(() => {
    if (session) navigate("/panel", { replace: true });
  }, [navigate, session]);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    const trimmedEmail = email.trim();
    if (trimmedEmail.length === 0) {
      setFieldError("Escriba su correo electrónico.");
      return;
    }
    if (password.length === 0 || repeat.length === 0) {
      setFieldError("Escriba la contraseña dos veces.");
      return;
    }
    if (password !== repeat) {
      setFieldError("Las contraseñas no coinciden.");
      return;
    }
    setFieldError(null);
    setSubmitting(true);
    try {
      await register(trimmedEmail, password);
      await refresh();
      navigate("/panel", { replace: true });
    } catch (cause) {
      setError(cause instanceof ApiError ? cause.message : "No se pudo crear la cuenta.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section aria-labelledby="registro-titulo">
      <h1 id="registro-titulo" tabIndex={-1}>
        Crear cuenta de prueba
      </h1>
      <div className="panel" style={{ maxWidth: "28rem" }}>
        <p className="field-hint">
          El alta crea una cuenta de prueba con su propio tenant. Use datos sintéticos: esta
          aplicación no procesa datos personales reales en pruebas.
        </p>
        {error ? <Banner tone="error">{error}</Banner> : null}
        <form onSubmit={(event) => void handleSubmit(event)} noValidate>
          <TextField
            label="Correo electrónico"
            hint="Dirección completa, por ejemplo nombre@example.invalid."
            type="email"
            autoComplete="email"
            value={email}
            onChange={setEmail}
            required
            maxLength={200}
            disabled={submitting}
          />
          <PasswordField
            label="Contraseña"
            hint="La política de robustez la decide el servidor."
            autoComplete="new-password"
            value={password}
            onChange={setPassword}
            required
            disabled={submitting}
          />
          <PasswordField
            label="Repetir contraseña"
            hint="Debe coincidir con la contraseña."
            autoComplete="new-password"
            value={repeat}
            onChange={setRepeat}
            required
            disabled={submitting}
          />
          {fieldError ? (
            <p className="field-error" role="alert">
              {fieldError}
            </p>
          ) : null}
          <button type="submit" className="button" disabled={submitting} aria-busy={submitting}>
            {submitting ? "Creando cuenta…" : "Crear cuenta"}
          </button>
        </form>
        <p className="field-hint">
          ¿Ya tiene una cuenta? <Link to="/sesion">Inicie sesión</Link>.
        </p>
      </div>
    </section>
  );
}
