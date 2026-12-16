import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import { Link as RouterLink } from "react-router";

import { EmptyState } from "../components/ui/EmptyState";
import { useSession } from "../session/SessionContext";

/**
 * Explicit destination for a denied access. It explains the situation in Spanish and offers the two
 * safe ways out: back to the dashboard or out of the session. It does not reveal which policy, role
 * or record caused the denial.
 */
export function AccessDeniedPage() {
  const { signOut } = useSession();

  async function leave() {
    await signOut();
    window.location.assign("/sesion");
  }

  return (
    <section aria-labelledby="acceso-denegado-titulo">
      <Typography
        variant="h1"
        component="h1"
        id="acceso-denegado-titulo"
        tabIndex={-1}
        sx={{ mb: 2 }}
      >
        Acceso denegado
      </Typography>
      <EmptyState
        title="Acceso denegado"
        hint="Su sesión no tiene permisos para la sección solicitada. El servidor autoriza cada operación con las políticas del rol y del tenant activos; esta pantalla no las interpreta. Si necesita esa sección, pida a un administrador del tenant que revise su rol."
        action={{ label: "Cerrar sesión", onClick: () => void leave() }}
      />
      <Button variant="outlined" component={RouterLink} to="/panel" sx={{ mt: 1 }}>
        Volver al panel principal
      </Button>
    </section>
  );
}
