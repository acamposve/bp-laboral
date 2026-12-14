import Typography from "@mui/material/Typography";

import { EmptyState, Loading } from "../components/Status";
import { DetailList } from "../components/ui/DetailList";
import { PanelCard } from "../components/ui/PanelCard";
import { useSession } from "../session/SessionContext";

export function DashboardPage() {
  const { session, loading, error } = useSession();

  if (loading) return <Loading label="Consultando la sesión…" />;

  return (
    <section aria-labelledby="panel-titulo">
      <Typography variant="h1" component="h1" id="panel-titulo" tabIndex={-1} sx={{ mb: 2 }}>
        Panel principal
      </Typography>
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
    </section>
  );
}
