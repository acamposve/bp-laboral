import { useId, useState } from "react";

import { changeAccountEmail, changeAccountPassword } from "../../api/commands";
import type { AccountProfile } from "../../api/commands";
import { useMutation } from "../../hooks/useMutation";
import { Banner } from "../Status";
import { PasswordField, TextField } from "../forms/Fields";

import type { ReactNode } from "react";

/**
 * R-ACC self-service credential forms. They are deliberately *not* wrapped in `WritePanel`: the
 * account controller is the owner-approved exception to the reference-tenant write guard (the only
 * administrator of the shared catalogs lives in tenant 83), so any authenticated person can rotate
 * their own credentials. The panel checks presence and equality only; the password policy, the
 * current-password check, the email format and the uniqueness belong to the server.
 */

function Panel({
  title,
  description,
  children,
}: {
  title: string;
  description: string;
  children: ReactNode;
}) {
  const headingId = useId();
  return (
    <section className="panel" aria-labelledby={headingId} style={{ marginTop: "1rem" }}>
      <h2 className="panel-title" id={headingId}>
        {title}
      </h2>
      <p className="field-hint">{description}</p>
      {children}
    </section>
  );
}

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

function SubmitButton({ pending, children }: { pending: boolean; children: ReactNode }) {
  return (
    <button className="button" type="submit" disabled={pending} aria-busy={pending}>
      {pending ? "Guardando…" : children}
    </button>
  );
}

export function EmailChangePanel({
  onChanged,
}: {
  /** Receives the profile the server returned; the page refreshes the session with it. */
  onChanged: (profile: AccountProfile) => void | Promise<void>;
}) {
  const mutation = useMutation();
  const [currentPassword, setCurrentPassword] = useState("");
  const [email, setEmail] = useState("");
  const [passwordError, setPasswordError] = useState<string | null>(null);
  const [emailError, setEmailError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedEmail = email.trim();
    let invalid = false;
    if (currentPassword.length === 0) {
      setPasswordError("Escriba su contraseña actual.");
      invalid = true;
    } else {
      setPasswordError(null);
    }
    if (trimmedEmail.length === 0) {
      setEmailError("Escriba el correo nuevo.");
      invalid = true;
    } else {
      setEmailError(null);
    }
    if (invalid) return;

    const changed = await mutation.run(
      () => changeAccountEmail({ currentPassword, email: trimmedEmail }),
      "Correo electrónico actualizado.",
    );
    if (changed) {
      // The credential commands rotate the security stamp: the cookie was re-issued and the
      // identity shown by the session context is now stale, so the page refreshes it.
      setCurrentPassword("");
      setEmail("");
      await onChanged(changed.profile);
    }
  }

  return (
    <Panel
      title="Cambio de correo electrónico"
      description="El correo es la identidad visible de la cuenta. El servidor comprueba la contraseña actual, el formato del correo y que no esté ya asociado a otra cuenta; esta pantalla solo envía los valores."
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <PasswordField
          label="Contraseña actual"
          hint="Se comprueba en el servidor y no se muestra ni se guarda en el navegador."
          autoComplete="current-password"
          value={currentPassword}
          onChange={setCurrentPassword}
          required
          error={passwordError ?? undefined}
          disabled={mutation.pending}
        />
        <TextField
          label="Correo nuevo"
          hint="Dirección completa, sin nombre visible ni espacios."
          type="email"
          autoComplete="email"
          value={email}
          onChange={setEmail}
          required
          maxLength={200}
          error={emailError ?? undefined}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Cambiar correo</SubmitButton>
      </form>
    </Panel>
  );
}

export function PasswordChangePanel() {
  const mutation = useMutation();
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [repeatPassword, setRepeatPassword] = useState("");
  const [newError, setNewError] = useState<string | null>(null);
  const [repeatError, setRepeatError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // Only what the browser can know: both fields are present and have the same value. The
    // robustness policy is never duplicated here; the server decides it and answers `weak_password`
    // or `same_password`, which the shared banner shows translated.
    let invalid = false;
    if (newPassword.length === 0) {
      setNewError("Escriba la contraseña nueva.");
      invalid = true;
    } else {
      setNewError(null);
    }
    if (repeatPassword.length === 0) {
      setRepeatError("Repita la contraseña nueva.");
      invalid = true;
    } else if (newPassword !== repeatPassword) {
      setRepeatError("Las contraseñas nuevas no coinciden.");
      invalid = true;
    } else {
      setRepeatError(null);
    }
    if (invalid) return;

    const changed = await mutation.run(
      () => changeAccountPassword({ currentPassword, newPassword }),
      "Contraseña actualizada.",
    );
    if (changed) {
      setCurrentPassword("");
      setNewPassword("");
      setRepeatPassword("");
    }
  }

  return (
    <Panel
      title="Cambio de contraseña"
      description="La contraseña nueva debe ser distinta de la actual y cumplir la política del servidor. Esta pantalla solo comprueba que los dos campos coinciden y no están vacíos."
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <PasswordField
          label="Contraseña actual"
          hint="Se comprueba en el servidor y no se muestra ni se guarda en el navegador."
          autoComplete="current-password"
          value={currentPassword}
          onChange={setCurrentPassword}
          required
          disabled={mutation.pending}
        />
        <PasswordField
          label="Contraseña nueva"
          hint="La política de longitud y composición la decide el servidor."
          autoComplete="new-password"
          value={newPassword}
          onChange={setNewPassword}
          required
          error={newError ?? undefined}
          disabled={mutation.pending}
        />
        <PasswordField
          label="Repetir contraseña nueva"
          hint="Debe coincidir con la contraseña nueva; se comprueba en el navegador."
          autoComplete="new-password"
          value={repeatPassword}
          onChange={setRepeatPassword}
          required
          error={repeatError ?? undefined}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Cambiar contraseña</SubmitButton>
      </form>
    </Panel>
  );
}
