import { Link } from "react-router";

/** 404 screen with a clear way back (WCAG 2.4.8 location / usability). */
export function NotFoundPage() {
  return (
    <section aria-labelledby="no-encontrado-titulo">
      <h1 id="no-encontrado-titulo" tabIndex={-1}>
        Página no encontrada
      </h1>
      <div className="panel">
        <p>La dirección solicitada no existe en esta aplicación.</p>
        <Link to="/panel" className="button button-secondary">
          Volver al panel principal
        </Link>
      </div>
    </section>
  );
}
