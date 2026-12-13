import { Link, NavLink, Outlet } from "react-router";

import { useSession } from "../session/SessionContext";

type NavItem = { to: string; label: string };

const workItems: NavItem[] = [
  { to: "/panel", label: "Panel" },
  { to: "/estructura", label: "Estructura" },
  { to: "/valoracion", label: "Valoración" },
  { to: "/bandas", label: "Bandas" },
  { to: "/resultados", label: "Resultados" },
  { to: "/operaciones", label: "Operaciones" },
  { to: "/beneficios", label: "Beneficios" },
  { to: "/desempeno", label: "Desempeño" },
];

const organizationItems: NavItem[] = [
  { to: "/empresa", label: "Empresa" },
  { to: "/administracion", label: "Administración" },
  { to: "/catalogos", label: "Catálogos" },
  { to: "/documentos", label: "Documentos" },
  { to: "/importaciones", label: "Importaciones" },
];

const accountItems: NavItem[] = [
  { to: "/tenant", label: "Contexto" },
  { to: "/cuenta", label: "Mi cuenta" },
  { to: "/privacidad", label: "Privacidad" },
];

function navLinkClassName({ isActive }: { isActive: boolean }): string {
  return isActive ? "app-nav-link is-active" : "app-nav-link";
}

function NavList({ items }: { items: NavItem[] }) {
  return (
    <>
      {items.map((item) => (
        <li key={item.to}>
          <NavLink to={item.to} className={navLinkClassName}>
            {item.label}
          </NavLink>
        </li>
      ))}
    </>
  );
}

/**
 * Workbench shell (A-004). The anonymous state keeps the navigation deliberately short: the
 * dashboard, the privacy note and the sign-in action are the only useful destinations before a
 * session exists. Once authenticated, the rail groups the day-to-day work, the organization
 * administration and the account.
 */
export function AppShell() {
  const { session, signOut } = useSession();

  return (
    <div className="app-shell">
      <a href="#contenido" className="skip-link">
        Saltar al contenido principal
      </a>
      <header className="app-header">
        <div className="app-header-inner">
          <Link to="/panel" className="brand">
            <span className="brand-mark" aria-hidden="true">
              BP
            </span>
            <span>
              <span className="brand-name">BPlaboral</span>
              <span className="brand-sub">Mesa de trabajo</span>
            </span>
          </Link>
          <div className="app-header-actions">
            {session ? (
              <>
                <span className="tenant-chip">
                  Tenant {session.tenant.tenantId ?? "—"}
                </span>
                <button
                  type="button"
                  className="button button-ghost button-sm"
                  onClick={() => void signOut()}
                >
                  Cerrar sesión
                </button>
              </>
            ) : (
              <Link to="/sesion" className="button button-sm">
                Iniciar sesión
              </Link>
            )}
          </div>
        </div>
        <nav aria-label="Navegación principal" className="app-nav">
          <ul className="app-nav-list">
            {session ? (
              <>
                <NavList items={workItems} />
                <li className="app-nav-divider" aria-hidden="true" />
                <NavList items={organizationItems} />
                <li className="app-nav-divider" aria-hidden="true" />
                <NavList items={accountItems} />
                {session.tenant.isPlatformAdmin ? (
                  <li>
                    <NavLink to="/referencia" className={navLinkClassName}>
                      Referencia
                    </NavLink>
                  </li>
                ) : null}
              </>
            ) : (
              <NavList items={[{ to: "/panel", label: "Panel" }, ...accountItems.slice(-1)]} />
            )}
          </ul>
        </nav>
      </header>
      <main id="contenido" className="app-main" tabIndex={-1}>
        <Outlet />
      </main>
      <footer className="app-footer">
        <p>BPlaboral — entorno de trabajo. Datos exclusivamente sintéticos.</p>
      </footer>
    </div>
  );
}
