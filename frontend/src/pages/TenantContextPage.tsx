import { Banner, EmptyState } from "../components/Status";

/**
 * Tenant context screen (F1). Tenant isolation (legacy 83/0/1 reference tenants and
 * default-deny policies) is enforced by the backend; this screen only presents the
 * context the authenticated session already holds. No tenant data is fetched yet.
 */
export function TenantContextPage() {
  return (
    <section aria-labelledby="tenant-titulo">
      <h1 id="tenant-titulo" tabIndex={-1}>
        Contexto de empresa
      </h1>
      <div className="panel">
        <h2 className="panel-title">Tenant activo</h2>
        <Banner tone="info">
          La sesión autenticada define el tenant activo. El aislamiento por tenant
          (referencia 83/0/1 excluidos) y las políticas <em>default-deny</em> se aplican en el
          backend; esta pantalla solo muestra el contexto recibido.
        </Banner>
        <EmptyState
          title="Sin contexto de tenant"
          hint="Inicie sesión para que el backend establezca el tenant de la sesión."
        />
      </div>
    </section>
  );
}
