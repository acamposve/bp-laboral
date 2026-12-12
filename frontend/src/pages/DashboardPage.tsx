import { EmptyState, Loading } from "../components/Status";
import { useSession } from "../session/SessionContext";

export function DashboardPage() {
  const { session, loading, error } = useSession();

  if (loading) return <Loading label="Consultando la sesión…" />;

  return (
    <section aria-labelledby="panel-titulo">
      <h1 id="panel-titulo" tabIndex={-1}>
        Panel principal
      </h1>
      <div className="panel">
        <h2 className="panel-title">Contexto de sesión</h2>
        {error ? <p role="alert">{error}</p> : null}
        {session ? (
          <dl className="data-table">
            <dt>Identidad</dt>
            <dd>{session.identity.displayName}</dd>
            <dt>Tenant</dt>
            <dd>
              {session.tenant.tenantId ?? "sin tenant"} · {session.tenant.kind ?? "sin tipo"}
            </dd>
            <dt>Roles</dt>
            <dd>{session.identity.roles.join(", ") || "sin roles"}</dd>
            <dt>Permisos efectivos</dt>
            <dd>{session.permissions.length}</dd>
          </dl>
        ) : (
          <EmptyState
            title="Sesión no iniciada"
            hint="Inicie sesión para consultar el contexto multi-tenant autorizado."
          />
        )}
      </div>
    </section>
  );
}
