import { Banner, EmptyState, Loading } from "../components/Status";
import { useSession } from "../session/SessionContext";

export function TenantContextPage() {
  const { session, loading } = useSession();

  return (
    <section aria-labelledby="tenant-titulo">
      <h1 id="tenant-titulo" tabIndex={-1}>
        Contexto de empresa
      </h1>
      <div className="panel">
        <h2 className="panel-title">Tenant activo</h2>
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
            <dl>
              <dt>Identificador</dt>
              <dd>{session.tenant.tenantId ?? "—"}</dd>
              <dt>Tipo</dt>
              <dd>{session.tenant.kind ?? "—"}</dd>
              <dt>Administrador de plataforma</dt>
              <dd>{session.tenant.isPlatformAdmin ? "Sí" : "No"}</dd>
              <dt>Solo lectura</dt>
              <dd>{session.tenant.isReadOnly ? "Sí" : "No"}</dd>
            </dl>
          </>
        ) : null}
      </div>
    </section>
  );
}
