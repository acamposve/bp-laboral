import { Hint } from "../ui/Text";
import { PanelCard } from "../ui/PanelCard";
import { pastelTokens } from "../../theme/pastelTheme";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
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
    <PanelCard title="Cuartiles del paquete anual">
      <Hint>
        Máximo del alcance:{" "}
        {view.maxAnnualPackage === null
          ? "n/d"
          : `${money(view.maxAnnualPackage)} ${view.currency}`}{" "}
        · {formatCount(view.jobCount)} cargos · {formatCount(view.classifiedCount)} clasificados ·{" "}
        {view.departmentName ? `departamento ${view.departmentName}` : "todo el tenant"}.
      </Hint>
      {message ? <Hint role="status">{message}</Hint> : null}
      <TableContainer sx={{ mb: 2 }}>
        <Table size="small">
          <caption>Distribución de cargos por cuartil del paquete anual.</caption>
          <TableHead>
            <TableRow>
              <TableCell component="th" scope="col">
                Cuartil
              </TableCell>
              <TableCell component="th" scope="col">
                Rango del máximo
              </TableCell>
              <TableCell component="th" scope="col">
                Cargos
              </TableCell>
              <TableCell component="th" scope="col">
                % del total
              </TableCell>
              <TableCell component="th" scope="col">
                Distribución
              </TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {view.buckets.map((bucket) => (
              <TableRow key={bucket.code}>
                <TableCell component="th" scope="row">
                  {bucket.label}
                </TableCell>
                <TableCell>{bucket.rangeLabel}</TableCell>
                <TableCell>{formatCount(bucket.count)}</TableCell>
                <TableCell>
                  {bucket.percentageOfJobs === null ? "n/d" : `${bucket.percentageOfJobs} %`}
                </TableCell>
                <TableCell>
                  <svg
                    role="img"
                    aria-label={`${bucket.label}: ${formatCount(bucket.count)} de ${formatCount(view.jobCount)} cargos`}
                    width={BAR_WIDTH}
                    height="14"
                    viewBox={`0 0 ${BAR_WIDTH} 14`}
                    focusable="false"
                  >
                    <rect
                      width={BAR_WIDTH}
                      height="14"
                      rx="3"
                      fill={pastelTokens.surfaceTintStrong}
                    />
                    <rect
                      width={barWidth(bucket)}
                      height="14"
                      rx="3"
                      fill={pastelTokens.primaryMain}
                    />
                  </svg>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      {view.jobs.length > 0 ? (
        <TableContainer sx={{ mb: 2 }}>
          <Table size="small">
            <caption>
              Cargos y su cuartil; el porcentaje se calcula sobre el máximo del alcance.
            </caption>
            <TableHead>
              <TableRow>
                <TableCell component="th" scope="col">
                  Cargo
                </TableCell>
                <TableCell component="th" scope="col">
                  Departamento
                </TableCell>
                <TableCell component="th" scope="col">
                  Paquete anual ({view.currency})
                </TableCell>
                <TableCell component="th" scope="col">
                  % del máximo
                </TableCell>
                <TableCell component="th" scope="col">
                  Cuartil
                </TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {view.jobs.map((job) => (
                <TableRow key={job.jobRoleId}>
                  <TableCell component="th" scope="row">
                    {job.jobName}
                  </TableCell>
                  <TableCell>{job.departmentName}</TableCell>
                  <TableCell>{money(job.annualPackage)}</TableCell>
                  <TableCell>
                    {job.percentOfMax === null ? "n/d" : `${job.percentOfMax} %`}
                  </TableCell>
                  <TableCell>{job.bucketLabel ?? "n/d"}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : null}
      <Hint>{view.disclaimer}</Hint>
      <Hint component="ul" sx={{ pl: 2.5, m: 0 }}>
        {view.notes.map((note) => (
          <li key={note}>{note}</li>
        ))}
      </Hint>
    </PanelCard>
  );
}
