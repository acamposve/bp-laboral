import Box from "@mui/material/Box";
import Link from "@mui/material/Link";
import Typography from "@mui/material/Typography";
import { Link as RouterLink } from "react-router";

import { PanelCard } from "../components/ui/PanelCard";

/**
 * Static privacy note. It describes only what the application actually does with the data it
 * handles: no inventory of personal data, no retention period and no legal claim is invented.
 */
export function PrivacyPage() {
  return (
    <section aria-labelledby="privacidad-titulo">
      <Typography variant="h1" component="h1" id="privacidad-titulo" tabIndex={-1} sx={{ mb: 2 }}>
        Privacidad y tratamiento de datos
      </Typography>
      <PanelCard title="Datos que trata la aplicación">
        <Typography variant="body1">
          BPlaboral es un entorno de trabajo para la gestión de compensación y estructura de cargos.
          La aplicación trata únicamente los datos que usted escribe en sus formularios y los que el
          servidor le devuelve: cuenta, empresa, cargos, valoraciones, nómina, beneficios y
          desempeño del tenant activo.
        </Typography>
      </PanelCard>
      <PanelCard title="Datos sintéticos en pruebas">
        <Typography variant="body1">
          Las pruebas, demostraciones y entornos de referencia usan datos sintéticos. No se utilizan
          datos productivos reales en las pruebas, y los ejemplos de correo terminan en{" "}
          <Box component="code">@example.invalid</Box> para que no puedan corresponder a una persona
          real.
        </Typography>
      </PanelCard>
      <PanelCard title="Sesión y cookies">
        <Typography variant="body1">
          La sesión se guarda en una cookie HttpOnly que el navegador no puede leer desde el código
          de la página. El token antifalsificación se mantiene solo en memoria y se envía en la
          cabecera <Box component="code">X-CSRF-TOKEN</Box> en las operaciones de escritura. No se
          usan cookies de publicidad ni de seguimiento.
        </Typography>
      </PanelCard>
      <PanelCard title="Sus datos de cuenta">
        <Typography variant="body1">
          Puede consultar el correo, el rol y el estado de su cuenta, y cambiar su correo o su
          contraseña desde{" "}
          <Link component={RouterLink} to="/cuenta">
            Mi cuenta
          </Link>
          . Cada cambio exige la contraseña actual y lo valida el servidor.
        </Typography>
      </PanelCard>
    </section>
  );
}
