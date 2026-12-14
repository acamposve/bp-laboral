import Typography from "@mui/material/Typography";

import { Banner, EmptyState, Loading } from "../components/Status";
import { DetailList } from "../components/ui/DetailList";
import { PanelCard } from "../components/ui/PanelCard";
import { useSession } from "../session/SessionContext";

export function TenantContextPage() {
  const { session, loading } = useSession();

  return (
    <section aria-labelledby="tenant-titulo">
      <Typography variant="h1" component="h1" id="tenant-titulo" tabIndex={-1} sx={{ mb: 2 }}>
        Contexto de empresa
      </Typography>
      <PanelCard title="Tenant activo">
        {loading ? <Loading label="Consultando el tenant activo…" /> : null}
        {!loading && !session ? (
          <EmptyState
            title="Sin contexto de tenant"
            hint="Inicie sesión para que el backend establezca el tenant de la sesión."
          />
        ) : null}
        {session ? (
          <>
            <Banner tone={session.tenant.isReference ? "warn" : "info"}>
              {session.tenant.isReference
                ? "Contexto de referencia/prueba: solo lectura. Los tenants 83/0/1 no son tenants operativos."
                : "El tenant activo lo resuelve el backend desde la sesión; el navegador no puede seleccionarlo."}
            </Banner>
            <DetailList
              items={[
                { label: "Identificador", value: session.tenant.tenantId ?? "—" },
                { label: "Tipo", value: session.tenant.kind ?? "—" },
                {
                  label: "Administrador de plataforma",
                  value: session.tenant.isPlatformAdmin ? "Sí" : "No",
                },
                { label: "Solo lectura", value: session.tenant.isReadOnly ? "Sí" : "No" },
              ]}
            />
          </>
        ) : null}
      </PanelCard>
    </section>
  );
}
