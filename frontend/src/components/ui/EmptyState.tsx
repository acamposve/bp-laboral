import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";

/**
 * Empty state for panels and screens without data. Extends the former `Status.EmptyState` with an
 * optional call-to-action (e.g. "Crear el primer periodo" scrolling to the write panel) and an
 * optional icon. Announced politely via `role="status"`; the CTA is a real button so keyboard and
 * screen-reader users reach the same action.
 */
export function EmptyState({
  title,
  hint,
  action,
}: {
  title: string;
  hint?: string;
  action?: { label: string; onClick: () => void };
}) {
  return (
    <Box role="status" sx={{ py: 4, textAlign: "center" }}>
      <Typography variant="h6" component="p" sx={{ mb: 0.5 }}>
        {title}
      </Typography>
      {hint ? (
        <Typography variant="body2" color="text.secondary" sx={{ mb: action ? 2 : 0 }}>
          {hint}
        </Typography>
      ) : null}
      {action ? (
        <Button variant="contained" size="small" onClick={action.onClick}>
          {action.label}
        </Button>
      ) : null}
    </Box>
  );
}
