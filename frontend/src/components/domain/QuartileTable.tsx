import type { QuartileBucket, QuartileView } from "../../api/quartiles";
import { formatCount, money } from "../../lib/format";

const BAR_WIDTH = 120;

function barWidth(bucket: QuartileBucket): number {
  if (bucket.percentageOfJobs === null) return 0;
  const percent = Number(bucket.percentageOfJobs);
  if (!Number.isFinite(percent)) return 0;
  return (BAR_WIDTH * Math.max(0, Math.min(100, percent))) / 100;
}

function statusMessage(view: QuartileView): string | null {
  if (view.nullReason === "no_jobs") {
    return "El periodo no tiene filas de nómina para el alcance consultado.";
  }
  if (view.nullReason === "zero_maximum") {
    return "El paquete anual máximo del alcance es 0; no hay una distribución que clasificar.";
  }
  return null;
}

/**
 * T3-11 read-only quartile view. The server supplies the buckets, counts, maximum and every
 * percentage; the browser only formats invariant decimal strings and draws a labelled bar. Each
 * bar carries its own text value, so the graphic never relies on colour alone.
 */
export function QuartileTable({ view }: { view: QuartileView }) {
  const message = statusMessage(view);
  return (
    <section className="panel stack-top" aria-labelledby="cuartiles-titulo">
      <h2 id="cuartiles-titulo" className="panel-title">
        Cuartiles del paquete anual
      </h2>
      <p className="field-hint">
        Máximo del alcance:{" "}
        {view.maxAnnualPackage === null
          ? "n/d"
          : `${money(view.maxAnnualPackage)} ${view.currency}`}{" "}
        · {formatCount(view.jobCount)} cargos · {formatCount(view.classifiedCount)} clasificados ·{" "}
        {view.departmentName ? `departamento ${view.departmentName}` : "todo el tenant"}.
      </p>
      {message ? <p role="status">{message}</p> : null}
      <table className="data-table">
        <caption>Distribución de cargos por cuartil del paquete anual.</caption>
        <thead>
          <tr>
            <th scope="col">Cuartil</th>
            <th scope="col">Rango del máximo</th>
            <th scope="col">Cargos</th>
            <th scope="col">% del total</th>
            <th scope="col">Distribución</th>
          </tr>
        </thead>
        <tbody>
          {view.buckets.map((bucket) => (
            <tr key={bucket.code}>
              <th scope="row">{bucket.label}</th>
              <td>{bucket.rangeLabel}</td>
              <td>{formatCount(bucket.count)}</td>
              <td>{bucket.percentageOfJobs === null ? "n/d" : `${bucket.percentageOfJobs} %`}</td>
              <td>
                <svg
                  role="img"
                  aria-label={`${bucket.label}: ${formatCount(bucket.count)} de ${formatCount(view.jobCount)} cargos`}
                  width={BAR_WIDTH}
                  height="14"
                  viewBox={`0 0 ${BAR_WIDTH} 14`}
                  focusable="false"
                >
                  <rect width={BAR_WIDTH} height="14" rx="3" fill="var(--surface-3)" />
                  <rect width={barWidth(bucket)} height="14" rx="3" fill="var(--accent-700)" />
                </svg>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {view.jobs.length > 0 ? (
        <table className="data-table">
          <caption>
            Cargos y su cuartil; el porcentaje se calcula sobre el máximo del alcance.
          </caption>
          <thead>
            <tr>
              <th scope="col">Cargo</th>
              <th scope="col">Departamento</th>
              <th scope="col">Paquete anual ({view.currency})</th>
              <th scope="col">% del máximo</th>
              <th scope="col">Cuartil</th>
            </tr>
          </thead>
          <tbody>
            {view.jobs.map((job) => (
              <tr key={job.jobRoleId}>
                <th scope="row">{job.jobName}</th>
                <td>{job.departmentName}</td>
                <td>{money(job.annualPackage)}</td>
                <td>{job.percentOfMax === null ? "n/d" : `${job.percentOfMax} %`}</td>
                <td>{job.bucketLabel ?? "n/d"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : null}
      <p className="field-hint">{view.disclaimer}</p>
      <ul className="field-hint">
        {view.notes.map((note) => (
          <li key={note}>{note}</li>
        ))}
      </ul>
    </section>
  );
}
