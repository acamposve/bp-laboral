import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router";

import { ApiError, signIn } from "../api/session";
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
    <section aria-labelledby="sesion-titulo">
      <h1 id="sesion-titulo" tabIndex={-1}>
        Iniciar sesión
      </h1>
      <div className="panel" style={{ maxWidth: "28rem" }}>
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
          <button type="submit" className="button" disabled={submitting}>
            {submitting ? "Ingresando…" : "Ingresar"}
          </button>
        </form>
        <p className="field-hint">
          ¿No tiene una cuenta? <Link to="/registro">Cree una cuenta de prueba</Link>.
        </p>
      </div>
    </section>
  );
}
