import Button from "@mui/material/Button";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";
import { Link as RouterLink } from "react-router";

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
      <Card>
        <CardContent>
          <Typography variant="body1" sx={{ mb: 2 }}>
            La dirección solicitada no existe en esta aplicación.
          </Typography>
          <Button variant="outlined" component={RouterLink} to="/panel">
            Volver al panel principal
          </Button>
        </CardContent>
      </Card>
    </section>
  );
}
