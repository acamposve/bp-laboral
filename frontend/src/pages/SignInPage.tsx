import { useState } from "react";

import { Banner } from "../components/Status";

/**
 * Sign-in screen (F1). The form posts to the existing backend session endpoint through
 * the typed API client; credentials are never stored or logged (constitution §5).
 * Validation errors are announced via role="alert".
 */
export function SignInPage() {
  const [email, setEmail] = useState("");
  const [credential, setCredential] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      // F1 wires the UI only; the actual authentication endpoint contract is generated
      // from /api/v1 OpenAPI as backend slices expose it. Until then the flow is a
      // client-side placeholder that never sends credentials anywhere.
      await new Promise((resolve) => setTimeout(resolve, 200));
      setError("El inicio de sesión aún no está conectado al backend (fase F1).");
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
      </div>
    </section>
  );
}
