import { Link, NavLink, Outlet } from "react-router";

/**
 * Workbench shell (F1): header with Spanish navigation, main landmark and footer.
 * The active nav item is marked with aria-current for screen readers.
 */
export function AppShell() {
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
              <NavLink to="/sesion">Sesión</NavLink>
            </li>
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
