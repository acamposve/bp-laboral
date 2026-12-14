import { Button } from "../ui/Button";
import { useState } from "react";

import { downloadPayrollCsv, downloadResultsCsv } from "../../api/exports";
import { useSession } from "../../session/SessionContext";
import { Banner } from "../Status";

type ExportKind = "results" | "payroll";
type ExportState = "idle" | "busy" | "done" | "error";

/**
 * Authorized CSV download action. The server decides permissions, tenant scope and audit; this
 * component only triggers the POST and exposes loading/success/error states to assistive tech.
 */
export function ExportCsvButton({ kind, periodId }: { kind: ExportKind; periodId: number }) {
  const { session } = useSession();
  const [state, setState] = useState<ExportState>("idle");
  const [error, setError] = useState<string | null>(null);

  // Reference/test tenants are read-only for writes and exports; hide the action rather than
  // offering a button the server will refuse.
  if (session?.tenant.isReadOnly) {
    return null;
  }

  const handleClick = async () => {
    setState("busy");
    setError(null);
    try {
      await (kind === "results" ? downloadResultsCsv(periodId) : downloadPayrollCsv(periodId));
      setState("done");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "No se pudo generar la exportación.");
      setState("error");
    }
  };

  return (
    <div className="export-actions">
      <Button
        type="button"
        className="button button-ghost button-sm"
        aria-busy={state === "busy"}
        disabled={state === "busy"}
        onClick={() => void handleClick()}
      >
        {state === "busy" ? "Generando CSV…" : "Exportar CSV"}
      </Button>
      {state === "done" ? <p role="status">CSV descargado.</p> : null}
      {state === "error" && error ? <Banner tone="error">{error}</Banner> : null}
    </div>
  );
}
