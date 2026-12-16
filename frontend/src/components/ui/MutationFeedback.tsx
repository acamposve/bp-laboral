import type { ReactNode } from "react";

import { Banner } from "../Status";
import { Button } from "./Button";

/**
 * Shared mutation feedback pair. Every write panel shows the server's error/success through
 * `MutationFeedback` (error first, then success) and submits through `SubmitButton`, which
 * announces the busy state with `aria-busy` and a fixed busy label ("Guardando…" by default).
 */
export function MutationFeedback({
  error,
  success,
}: {
  error: string | null;
  success: string | null;
}) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

export function SubmitButton({
  pending,
  secondary = false,
  disabled = false,
  busyLabel = "Guardando…",
  children,
}: {
  pending: boolean;
  /** Secondary visual weight (e.g. "Cerrar periodo", "Desactivar"). */
  secondary?: boolean;
  disabled?: boolean;
  busyLabel?: string;
  children: ReactNode;
}) {
  return (
    <Button
      className={secondary ? "button button-secondary" : "button"}
      type="submit"
      disabled={pending || disabled}
      aria-busy={pending}
    >
      {pending ? busyLabel : children}
    </Button>
  );
}
