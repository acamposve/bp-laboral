import { Link, NavLink, Outlet } from "react-router";

import { useSession } from "../session/SessionContext";

export function AppShell() {
  const { session, signOut } = useSession();

  return (
    <div className="app-shell">
      <a href="#contenido" className="skip-link">
        Saltar al contenido principal
      </a>
      <header className="app-header">
        <Link to="/" className="panel-title" style={{ textDecoration: "none", color: "inherit" }}>
          BPlaboral
        </Link>
        <nav aria-label="Navegación principal">
          <ul style={{ display: "flex", gap: "1rem", listStyle: "none", margin: 0, padding: 0 }}>
            <li>
              <NavLink to="/panel">Panel</NavLink>
            </li>
            <li>
              <NavLink to="/tenant">Contexto</NavLink>
            </li>
            <li>
              <NavLink to="/estructura">Estructura</NavLink>
            </li>
            <li>
              <NavLink to="/valoracion">Valoración</NavLink>
            </li>
            <li>
              <NavLink to="/bandas">Bandas</NavLink>
            </li>
            <li>
              <NavLink to="/resultados">Resultados</NavLink>
            </li>
            <li>
              <NavLink to="/operaciones">Operaciones</NavLink>
            </li>
            <li>
              <NavLink to="/beneficios">Beneficios</NavLink>
            </li>
            <li>
              <NavLink to="/desempeno">Desempeño</NavLink>
            </li>
            <li>
              <NavLink to="/empresa">Empresa</NavLink>
            </li>
            <li>
              <NavLink to="/administracion">Administración</NavLink>
            </li>
            {/* R-83 read/manage policies are PlatformAdminOnly: the entry is shown only to the
                role the server authorizes, so a customer never lands on a denied screen. */}
            {session?.tenant.isPlatformAdmin ? (
              <li>
                <NavLink to="/referencia">Referencia</NavLink>
              </li>
            ) : null}
            <li>
              <NavLink to="/catalogos">Catálogos</NavLink>
            </li>
            <li>
              <NavLink to="/documentos">Documentos</NavLink>
            </li>
            <li>
              <NavLink to="/importaciones">Importaciones</NavLink>
            </li>
            <li>
              <NavLink to="/cuenta">Mi cuenta</NavLink>
            </li>
            <li>
              <NavLink to="/privacidad">Privacidad</NavLink>
            </li>
            {!session ? (
              <li>
                <NavLink to="/sesion">Sesión</NavLink>
              </li>
            ) : (
              <li>
                <button type="button" className="button" onClick={() => void signOut()}>
                  Cerrar sesión
                </button>
              </li>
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
