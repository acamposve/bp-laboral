import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";

import { EmptyState, Loading } from "../components/Status";
import { DetailList } from "../components/ui/DetailList";
import { KpiRow } from "../components/ui/KpiRow";
import { PanelCard } from "../components/ui/PanelCard";
import { useSession } from "../session/SessionContext";

const ROLE_LABELS: Record<string, string> = {
  Customer: "Cliente",
  PlatformAdmin: "Administrador de plataforma",
  TenantAdmin: "Administrador del tenant",
  Trial: "Prueba",
};

export function DashboardPage() {
  const { session, loading, error } = useSession();

  if (loading) return <Loading label="Consultando la sesión…" />;

  return (
    <section aria-labelledby="panel-titulo">
      <Typography variant="h1" component="h1" id="panel-titulo" tabIndex={-1} sx={{ mb: 2 }}>
        Panel principal
      </Typography>
      {session ? (
        <KpiRow
          items={[
            {
              label: "Identidad",
              value: session.identity.displayName,
              detail: "Sesión efectiva",
            },
            {
              label: "Roles",
              value:
                session.identity.roles.map((role) => ROLE_LABELS[role] ?? role).join(", ") ||
                "sin roles",
              detail: "Roles del tenant activo",
            },
            {
              label: "Permisos efectivos",
              value: session.permissions.length,
              detail: "Catálogo del servidor",
            },
            {
              label: "Tenant",
              value: session.tenant.tenantId ?? "sin tenant",
              detail: session.tenant.kind ?? "sin tipo",
            },
          ]}
        />
      ) : null}
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
          gap: 2.5,
          alignItems: "start",
        }}
      >
        <PanelCard title="Contexto de sesión">
          {error ? (
            <Typography role="alert" color="error" sx={{ mb: 1.5 }}>
              {error}
            </Typography>
          ) : null}
          {session ? (
            <DetailList
              items={[
                { label: "Identidad", value: session.identity.displayName },
                {
                  label: "Tenant",
                  value: `${session.tenant.tenantId ?? "sin tenant"} · ${session.tenant.kind ?? "sin tipo"}`,
                },
                {
                  label: "Roles",
                  value: session.identity.roles.join(", ") || "sin roles",
                },
                { label: "Permisos efectivos", value: session.permissions.length },
              ]}
            />
          ) : (
            <EmptyState
              title="Sesión no iniciada"
              hint="Inicie sesión para consultar el contexto multi-tenant autorizado."
            />
          )}
        </PanelCard>
        <PanelCard title="Accesos rápidos">
          <DetailList
            items={[
              { label: "Operaciones", value: "Periodos, nómina, beneficios y desempeño" },
              { label: "Estructura", value: "Departamentos, cargos y descripciones" },
              { label: "Valoración", value: "Puntajes, grados y procedencia" },
              { label: "Resultados", value: "Costo, compa-ratio y exportación CSV" },
            ]}
          />
        </PanelCard>
      </Box>
    </section>
  );
}
