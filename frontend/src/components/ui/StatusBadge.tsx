import Chip from "@mui/material/Chip";

/**
 * Semantic status chip for table rows and headers (Abierto/Cerrado, Activo/Inactivo, borrador/
 * finalizada…). Colours come from the theme palette so contrast stays WCAG AA (asserted in
 * `pastelTheme.test.ts`). Pure presentation: the label text is whatever the caller passes.
 */
export function StatusBadge({
  tone = "neutral",
  label,
}: {
  tone?: "neutral" | "success" | "warning" | "error" | "info" | "primary";
  label: string;
}) {
  const color =
    tone === "neutral"
      ? "default"
      : tone === "success"
        ? "success"
        : tone === "warning"
          ? "warning"
          : tone === "error"
            ? "error"
            : tone === "info"
              ? "info"
              : "primary";
  return <Chip color={color} size="small" label={label} />;
}
