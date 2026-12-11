import { EmptyState } from "../components/Status";

/**
 * Initial dashboard (F1): module overview with synthetic-only placeholders. Business
 * modules appear here as their backend slices expose /api/v1 contracts; nothing is
 * fetched yet, so the panel renders an explicit empty state.
 */
export function DashboardPage() {
  return (
    <section aria-labelledby="panel-titulo">
      <h1 id="panel-titulo" tabIndex={-1}>
        Panel principal
      </h1>
      <div className="panel">
        <h2 className="panel-title">Módulos de negocio</h2>
        <table className="data-table">
          <caption>Módulos disponibles para su tenant (datos sintéticos)</caption>
          <thead>
            <tr>
              <th scope="col">Módulo</th>
              <th scope="col">Estado</th>
            </tr>
          </thead>
          <tbody>
            <tr>
              <td>Evaluación de desempeño</td>
              <td>Backend listo — pantalla pendiente (Slice 5)</td>
            </tr>
            <tr>
              <td>Nómina y periodos</td>
              <td>Backend listo — pantalla pendiente (Slice 5)</td>
            </tr>
            <tr>
              <td>Beneficios</td>
              <td>Backend listo — pantalla pendiente (Slice 5)</td>
            </tr>
          </tbody>
        </table>
        <EmptyState
          title="Sin datos que mostrar todavía"
          hint="Las pantallas de negocio llegan con las siguientes fases; este panel es la vista inicial del andamiaje F1."
        />
      </div>
    </section>
  );
}
