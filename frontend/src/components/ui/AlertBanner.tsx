import Alert from "@mui/material/Alert";

import type { ReactNode } from "react";

type AlertTone = "info" | "success" | "warn" | "error";

/**
 * Single inline notice for the whole SPA. It unifies the former `Banner` (Status), the duplicated
 * `ReadOnlyBanner` (DomainPages/WorkspacePages) and the duplicated `Feedback` (Mutations/
 * OperationMutations) behind one component with four tones. Accessible roles are preserved:
 * errors announce with `role="alert"`, the rest announce politely with `role="status"`.
 */
export function AlertBanner({
  tone,
  children,
  sx,
}: {
  tone: AlertTone;
  children: ReactNode;
  sx?: Record<string, unknown>;
}) {
  const severity = tone === "warn" ? "warning" : tone;
  return (
    <Alert
      severity={severity}
      role={tone === "error" ? "alert" : "status"}
      sx={[{ mb: 2 }, ...(Array.isArray(sx) ? sx : [sx])]}
    >
      {children}
    </Alert>
  );
}
