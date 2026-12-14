import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import CircularProgress from "@mui/material/CircularProgress";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

/** Non-blocking inline notice (info/warn/error) with an accessible role. */
export function Banner({
  tone,
  children,
}: {
  tone: "info" | "warn" | "error";
  children: ReactNode;
}) {
  const severity = tone === "warn" ? "warning" : tone === "error" ? "error" : "info";
  return (
    <Alert severity={severity} role={tone === "error" ? "alert" : "status"} sx={{ mb: 2 }}>
      {children}
    </Alert>
  );
}

/** Empty state for panels without data (synthetic-only content, A-002). */
export function EmptyState({ title, hint }: { title: string; hint?: string }) {
  return (
    <Box sx={{ py: 3, textAlign: "center" }}>
      <Typography variant="h6" component="p" sx={{ mb: 0.5 }}>
        {title}
      </Typography>
      {hint ? (
        <Typography variant="body2" color="text.secondary">
          {hint}
        </Typography>
      ) : null}
    </Box>
  );
}

/** Loading state announced politely to assistive technology. */
export function Loading({ label }: { label: string }) {
  return (
    <Box
      role="status"
      aria-live="polite"
      sx={{ display: "flex", alignItems: "center", gap: 1.5, py: 2 }}
    >
      <CircularProgress size={18} aria-hidden />
      <Typography variant="body2" color="text.secondary">
        {label}
      </Typography>
    </Box>
  );
}
