import { Route, Routes } from "react-router";

/**
 * F0 scaffolding shell only (ADR 0003): no business behavior is approved or implemented.
 * Route changes move focus to the page heading per constitution §6; the skip link and
 * semantic structure are part of the accessibility baseline (WCAG 2.2 AA).
 */
export function App() {
  return (
    <>
      <a href="#contenido" className="skip-link">
        Saltar al contenido principal
      </a>
      <Routes>
        <Route
          path="*"
          element={
            <main id="contenido">
              <h1 tabIndex={-1}>BPlaboral</h1>
              <p>Andamiaje de la aplicación (fase F0). Sin funcionalidad de negocio.</p>
            </main>
          }
        />
      </Routes>
    </>
  );
}
