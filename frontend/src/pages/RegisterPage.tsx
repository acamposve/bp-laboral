import { useEffect, useState } from "react";

import Button from "@mui/material/Button";
import Link from "@mui/material/Link";
import Typography from "@mui/material/Typography";
import { Link as RouterLink, useNavigate } from "react-router";

import { ApiError, register } from "../api/session";
import { AuthScreen } from "../components/AuthScreen";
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
    <AuthScreen
      titleId="registro-titulo"
      eyebrow="Cuenta de prueba"
      title="Crear cuenta de prueba"
      lede="El alta crea una cuenta con su propio tenant y un periodo de prueba con permisos mínimos. Use datos sintéticos: esta aplicación no procesa datos personales reales."
      points={[
        "30 días de prueba con permisos mínimos.",
        "El servidor valida correo, contraseña y unicidad.",
        "Sin datos productivos ni credenciales reales.",
      ]}
    >
      <Typography variant="h2" component="h2" sx={{ mb: 2 }}>
        Datos de la cuenta
      </Typography>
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
        {fieldError ? <Banner tone="error">{fieldError}</Banner> : null}
        <Button
          type="submit"
          variant="contained"
          fullWidth
          disabled={submitting}
          aria-busy={submitting}
          sx={{ mt: 1 }}
        >
          {submitting ? "Creando cuenta…" : "Crear cuenta"}
        </Button>
      </form>
      <Typography variant="body2" color="text.secondary" sx={{ mt: 2 }}>
        ¿Ya tiene una cuenta?{" "}
        <Link component={RouterLink} to="/sesion">
          Inicie sesión
        </Link>
        .
      </Typography>
    </AuthScreen>
  );
}
