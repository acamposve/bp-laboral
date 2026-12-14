import Typography from "@mui/material/Typography";
import type { TypographyProps } from "@mui/material/Typography";

/**
 * Small typography helpers replacing the former `.field-hint`, `.field-error` and `.panel-title`
 * CSS classes with MUI typography. They keep the same accessible roles and document semantics.
 */
export function Hint({ children, ...rest }: TypographyProps) {
  return (
    <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }} {...rest}>
      {children}
    </Typography>
  );
}

export function FieldError({ children, ...rest }: TypographyProps) {
  return (
    <Typography
      variant="body2"
      color="error"
      sx={{ mt: 0.5, fontWeight: 500 }}
      {...rest}
      role="alert"
    >
      {children}
    </Typography>
  );
}

export function Legend({ children, ...rest }: TypographyProps) {
  return (
    <Typography component="legend" variant="subtitle2" sx={{ fontWeight: 600, mb: 1 }} {...rest}>
      {children}
    </Typography>
  );
}
