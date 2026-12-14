import Button from "@mui/material/Button";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";
import { Link as RouterLink, useNavigate } from "react-router";

import { useSession } from "../session/SessionContext";

/**
 * Explicit destination for a denied access. It explains the situation in Spanish and offers the two
 * safe ways out: back to the dashboard or out of the session. It does not reveal which policy, role
 * or record caused the denial.
 */
export function AccessDeniedPage() {
  const { signOut } = useSession();
  const navigate = useNavigate();

  async function leave() {
    await signOut();
    navigate("/sesion", { replace: true });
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
      <Card>
        <CardContent>
          <Typography variant="body1" sx={{ mb: 1.5 }}>
            Su sesión no tiene permisos para la sección solicitada. El servidor autoriza cada
            operación con las políticas del rol y del tenant activos; esta pantalla no las
            interpreta.
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Si necesita esa sección, pida a un administrador del tenant que revise su rol. Si cree
            que se trata de un error, cierre la sesión y vuelva a iniciarla.
          </Typography>
          <Button variant="outlined" component={RouterLink} to="/panel" sx={{ mr: 1.5, mb: 1 }}>
            Volver al panel principal
          </Button>
          <Button variant="contained" onClick={() => void leave()} sx={{ mb: 1 }}>
            Cerrar sesión
          </Button>
        </CardContent>
      </Card>
    </section>
  );
}
