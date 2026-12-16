import Link from "@mui/material/Link";
import Typography from "@mui/material/Typography";
import { Link as RouterLink } from "react-router";

import { EmptyState } from "../components/ui/EmptyState";

/** 404 screen with a clear way back (WCAG 2.4.8 location / usability). */
export function NotFoundPage() {
  return (
    <section aria-labelledby="no-encontrado-titulo">
      <Typography
        variant="h1"
        component="h1"
        id="no-encontrado-titulo"
        tabIndex={-1}
        sx={{ mb: 2 }}
      >
        Página no encontrada
      </Typography>
      <EmptyState
        title="404"
        hint="La dirección solicitada no existe en esta aplicación."
        action={{ label: "Volver al panel principal", onClick: () => history.back() }}
      />
      <Link component={RouterLink} to="/panel" sx={{ display: "block", mt: 1 }}>
        Volver al panel principal
      </Link>
    </section>
  );
}
