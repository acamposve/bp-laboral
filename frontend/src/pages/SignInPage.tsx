import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router";

import { ApiError, signIn } from "../api/session";
import { AuthScreen } from "../components/AuthScreen";
import { Banner } from "../components/Status";
import { useSession } from "../session/SessionContext";

export function SignInPage() {
  const [email, setEmail] = useState("");
  const [credential, setCredential] = useState("");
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
    setSubmitting(true);
    try {
      await signIn(email, credential);
      await refresh();
      navigate("/panel", { replace: true });
    } catch (cause) {
      setError(cause instanceof ApiError ? cause.message : "No se pudo iniciar sesión.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AuthScreen
      titleId="sesion-titulo"
      eyebrow="Mesa de trabajo"
      title="Iniciar sesión"
      lede="Compensación, estructura y desempeño en una sola mesa. El servidor resuelve el tenant y calcula cada cifra; la interfaz solo la presenta."
      points={[
        "Nómina, bandas y resultados con cálculo en servidor.",
        "Contexto de empresa resuelto desde la sesión, nunca desde el navegador.",
        "Datos sintéticos y accesibilidad WCAG 2.2 AA.",
      ]}
    >
      <h2 className="panel-title">Acceso</h2>
      {error ? <Banner tone="error">{error}</Banner> : null}
      <form onSubmit={handleSubmit} noValidate>
        <div className="field">
          <label className="field-label" htmlFor="email">
            Correo electrónico
          </label>
          <input
            id="email"
            name="email"
            type="email"
            className="text-input"
            autoComplete="username"
            required
            value={email}
            onChange={(event) => setEmail(event.target.value)}
          />
        </div>
        <div className="field">
          <label className="field-label" htmlFor="credential">
            Contraseña
          </label>
          <input
            id="credential"
            name="credential"
            type="password"
            autoComplete="current-password"
            required
            className="text-input"
            value={credential}
            onChange={(event) => setCredential(event.target.value)}
          />
          <p className="field-hint">Use credenciales sintéticas de prueba únicamente.</p>
        </div>
        <button type="submit" className="button button-block" disabled={submitting}>
          {submitting ? "Ingresando…" : "Ingresar"}
        </button>
      </form>
      <p className="field-hint auth-alt">
        ¿No tiene una cuenta? <Link to="/registro">Cree una cuenta de prueba</Link>.
      </p>
    </AuthScreen>
  );
}
