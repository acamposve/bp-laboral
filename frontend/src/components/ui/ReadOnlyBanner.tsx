import { useSession } from "../../session/SessionContext";
import { AlertBanner } from "./AlertBanner";

/**
 * Context banner for read-only (reference/test) tenants. Shown at the top of every domain page:
 * the server rejects writes from these tenants anyway (fail-closed), so the UI explains instead
 * of offering controls the user cannot use.
 */
export function ReadOnlyBanner() {
  const { session } = useSession();
  if (!session?.tenant.isReadOnly) return null;
  return (
    <AlertBanner tone="warn">
      Contexto de referencia: solo lectura. No se ofrecen mutaciones.
    </AlertBanner>
  );
}
