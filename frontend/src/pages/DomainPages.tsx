import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import { Banner } from "../components/Status";
import {
  DataState,
  PageHeader,
  ScoreBar,
  Section,
  useDomainData,
} from "../components/domain/DomainUI";
import {
  ResultInputsPanel,
  SalaryBandParametersPanel,
} from "../components/domain/BandsResultsPanels";
import { ExportCsvButton } from "../components/domain/ExportCsvButton";
import { IndicatorTable } from "../components/domain/IndicatorTable";
import { QuartileTable } from "../components/domain/QuartileTable";
import {
  DepartmentPanel,
  DescriptionPanel,
  JobPanel,
  JobUpdatePanel,
  ValuationPanel,
} from "../components/domain/Mutations";
import {
  BenefitPanel,
  PayrollPanel,
  PerformancePanel,
  PeriodPanel,
} from "../components/domain/OperationMutations";
import { BenefitLevelsPanel } from "../components/domain/BenefitLevelsPanel";
import {
  getBenefitLevels,
  getBenefits,
  getOrganization,
  getPayroll,
  getPerformance,
  getPeriods,
  getResults,
  getSalaryBands,
  getValuations,
} from "../api/domain";
import { getIndicators } from "../api/indicators";
import { getQuartiles } from "../api/quartiles";
import type { SalaryBandRow } from "../api/domain";
import { useSession } from "../session/SessionContext";
import { money } from "../lib/format";
import { pastelTokens } from "../theme/pastelTheme";

function ReadOnlyBanner() {
  const { session } = useSession();
  if (!session?.tenant.isReadOnly) return null;
  return (
    <Banner tone="warn">Contexto de referencia: solo lectura. No se ofrecen mutaciones.</Banner>
  );
}

function BandBar({ row }: { row: SalaryBandRow }) {
  const min = Number(row.monthlyMinimum);
  const max = Number(row.monthlyMaximum);
  const mid = Number(row.monthlyMidpoint);
  const span = Math.max(1, max - min);
  const midPosition = Math.max(0, Math.min(100, ((mid - min) / span) * 100));
  return (
    <svg
      role="img"
      aria-label={`Banda grado ${row.gradeOrdinal}: mínimo ${money(min)}, medio ${money(mid)}, máximo ${money(max)}`}
      width="150"
      height="16"
      viewBox="0 0 150 16"
    >
      <rect width="150" height="16" rx="3" fill={pastelTokens.surfaceTintStrong} />
      <rect
        x="0"
        y="0"
        width={midPosition * 1.5}
        height="16"
        rx="3"
        fill={pastelTokens.primaryPastelStrong}
      />
      <circle cx={midPosition * 1.5} cy="8" r="4" fill={pastelTokens.primaryMain} />
    </svg>
  );
}

export function OrganizationPage() {
  const { data, loading, error, reload } = useDomainData(getOrganization);
  return (
    <section aria-labelledby="estructura-titulo">
      <PageHeader
        title="Estructura organizacional"
        description="Departamentos, cargos y línea de reporte del tenant activo."
      />
      <ReadOnlyBanner />
      <DataState
        loading={loading}
        error={error}
        empty={!loading && !error && (data?.length ?? 0) === 0}
      />
      {data?.map((department) => (
        <Section
          key={department.id}
          title={`${department.name} · ${department.category === "Administrative" ? "Administrativo" : "Taller"}`}
        >
          {!department.isActive ? <p role="status">Departamento inactivo.</p> : null}
          <TableContainer sx={{ mb: 2 }}>
            <Table size="small">
              <caption>Cargos de {department.name}</caption>
              <TableHead>
                <TableRow>
                  <TableCell component="th" scope="col">
                    Cargo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Reporta a
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Puntaje
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Grado
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Estado
                  </TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {department.jobs.map((job) => (
                  <TableRow key={job.id}>
                    <TableCell component="th" scope="row">
                      {job.name}
                    </TableCell>
                    <TableCell>{job.parentName ?? "—"}</TableCell>
                    <TableCell>{job.score ?? "—"}</TableCell>
                    <TableCell>{job.grade ?? "—"}</TableCell>
                    <TableCell>{job.isActive ? "Activo" : "Inactivo"}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Section>
      ))}
      {data && data.length > 0 ? (
        <>
          <DepartmentPanel departments={data} onChanged={reload} />
          <JobPanel departments={data} onChanged={reload} />
          <JobUpdatePanel departments={data} onChanged={reload} />
          <DescriptionPanel departments={data} onChanged={reload} />
        </>
      ) : null}
    </section>
  );
}

export function ValuationPage() {
  const { data, loading, error, reload } = useDomainData(getValuations);
  return (
    <section aria-labelledby="valoracion-titulo">
      <PageHeader
        title="Cargos y valoración"
        description="Puntaje canónico o directo, grado derivado, procedencia y marca de grado obsoleto."
      />
      <ReadOnlyBanner />
      <DataState
        loading={loading}
        error={error}
        empty={!loading && !error && (data?.length ?? 0) === 0}
      />
      {data && data.length > 0 ? (
        <TableContainer sx={{ mb: 2 }}>
          <Table size="small">
            <caption>
              Valoración más reciente por cargo; el cálculo se ejecuta en el servidor.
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
                  Categoría
                </TableCell>
                <TableCell component="th" scope="col">
                  Puntaje
                </TableCell>
                <TableCell component="th" scope="col">
                  Grado
                </TableCell>
                <TableCell component="th" scope="col">
                  Procedencia
                </TableCell>
                <TableCell component="th" scope="col">
                  Estado
                </TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {data.map((row) => (
                <TableRow key={row.jobRoleId}>
                  <TableCell component="th" scope="row">
                    {row.jobName}
                  </TableCell>
                  <TableCell>{row.departmentName}</TableCell>
                  <TableCell>
                    {row.category === "Administrative" ? "Administrativo" : "Taller"}
                  </TableCell>
                  <TableCell>
                    <ScoreBar score={row.score} /> {row.score ?? "—"}
                  </TableCell>
                  <TableCell>{row.grade ?? "—"}</TableCell>
                  <TableCell>{row.provenance ?? "Sin valoración"}</TableCell>
                  <TableCell>
                    {row.isStale ? "Grado obsoleto" : row.hasValuation ? "Vigente" : "Pendiente"}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : null}
      {data && data.length > 0 ? <ValuationPanel rows={data} onChanged={reload} /> : null}
    </section>
  );
}

export function BandsPage() {
  const { data, loading, error, reload } = useDomainData(
    async () => ({ administrative: await getSalaryBands(1), workshop: await getSalaryBands(2) }),
    [],
  );
  const bands = [data?.administrative, data?.workshop].filter(
    (band): band is NonNullable<typeof band> => Boolean(band),
  );
  return (
    <section aria-labelledby="bandas-titulo">
      <PageHeader
        title="Bandas salariales"
        description="Bandas BAN-1…BAN-7 por categoría, con mínimo, medio y máximo mensual/anual."
      />
      <ReadOnlyBanner />
      <DataState loading={loading} error={error} empty={!loading && !error && bands.length === 0} />
      {bands.map((band) => (
        <Section
          key={band.category}
          title={`Categoría ${band.category === "Administrative" ? "administrativa" : "taller"} · población ${band.population}`}
        >
          <TableContainer sx={{ mb: 2 }}>
            <Table size="small">
              <caption>Bandas de {band.category}; valores exactos calculados en servidor.</caption>
              <TableHead>
                <TableRow>
                  <TableCell component="th" scope="col">
                    Grado
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Rango
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Mínimo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Medio
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Máximo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Anual máximo
                  </TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {band.rows.map((row) => (
                  <TableRow key={row.gradeOrdinal}>
                    <TableCell component="th" scope="row">
                      {row.gradeOrdinal}
                    </TableCell>
                    <TableCell>
                      <BandBar row={row} />
                    </TableCell>
                    <TableCell>{money(row.monthlyMinimum)}</TableCell>
                    <TableCell>{money(row.monthlyMidpoint)}</TableCell>
                    <TableCell>{money(row.monthlyMaximum)}</TableCell>
                    <TableCell>{money(row.annualMaximum)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Section>
      ))}
      {bands.map((band) => (
        <SalaryBandParametersPanel key={band.category} band={band} onSaved={reload} />
      ))}
    </section>
  );
}

export function ResultsPage() {
  const periods = useDomainData(() => getPeriods(1));
  const periodId = periods.data?.[0] ? Number(periods.data[0].id) : undefined;
  const result = useDomainData(
    () => (periodId ? getResults(periodId) : Promise.resolve(null)),
    [periodId],
  );
  const indicators = useDomainData(
    () => (periodId ? getIndicators(periodId) : Promise.resolve(null)),
    [periodId],
  );
  const quartiles = useDomainData(
    () => (periodId ? getQuartiles(periodId) : Promise.resolve(null)),
    [periodId],
  );
  return (
    <section aria-labelledby="resultados-titulo">
      <PageHeader
        title="Resultados de compensación"
        description="Costo, diferencia y compa-ratio del periodo de nómina más reciente."
      />
      <ReadOnlyBanner />
      <DataState
        loading={periods.loading || result.loading || indicators.loading || quartiles.loading}
        error={periods.error ?? result.error ?? indicators.error ?? quartiles.error}
        empty={!periods.loading && !result.loading && !result.data}
      />
      {result.data ? (
        <>
          <p>
            Periodo: <strong>{result.data.periodName}</strong> · costo total:{" "}
            {money(result.data.totalCost)} · presupuesto: {money(result.data.budget)}
          </p>
          <TableContainer sx={{ mb: 2 }}>
            <Table size="small">
              <caption>Resultados por cargo; diferencias y ratios se calculan en servidor.</caption>
              <TableHead>
                <TableRow>
                  <TableCell component="th" scope="col">
                    Cargo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Departamento
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Costo anual
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Grado
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Compa-ratio
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Diferencia absoluta
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Antigüedad
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Presupuesto
                  </TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {result.data.rows.map((row) => (
                  <TableRow key={row.jobRoleId}>
                    <TableCell component="th" scope="row">
                      {row.jobName}
                    </TableCell>
                    <TableCell>{row.departmentName}</TableCell>
                    <TableCell>{money(row.annualCost)}</TableCell>
                    <TableCell>{row.grade ?? "—"}</TableCell>
                    <TableCell>
                      {row.compaRatio === null ? "n/d" : Number(row.compaRatio).toFixed(2)}
                    </TableCell>
                    <TableCell>
                      {row.absoluteDifference === null ? "n/d" : money(row.absoluteDifference)}
                    </TableCell>
                    <TableCell>{row.tenure}</TableCell>
                    <TableCell>{row.budgetDifference}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
          {indicators.data ? <IndicatorTable view={indicators.data} /> : null}
          {quartiles.data ? <QuartileTable view={quartiles.data} /> : null}
          {periodId ? <ExportCsvButton kind="results" periodId={periodId} /> : null}
          {periodId ? (
            <ResultInputsPanel
              key={periodId}
              periodId={periodId}
              result={result.data}
              onSaved={result.reload}
            />
          ) : null}
        </>
      ) : null}
    </section>
  );
}

export function OperationsPage() {
  const { data, loading, error, reload } = useDomainData(async () => {
    // One request per period kind: creating a benefit or evaluation period must be visible in
    // the very next render, so the page loads all three kinds rather than assuming payroll only.
    const [
      payrollPeriods,
      benefitPeriods,
      evaluationPeriods,
      benefits,
      levels,
      performance,
      valuations,
    ] = await Promise.all([
      getPeriods(1),
      getPeriods(2),
      getPeriods(3),
      getBenefits(),
      getBenefitLevels(),
      getPerformance(),
      getValuations(),
    ]);
    const payroll = payrollPeriods[0] ? await getPayroll(Number(payrollPeriods[0].id)) : [];
    return {
      payrollPeriods,
      benefitPeriods,
      evaluationPeriods,
      allPeriods: [...payrollPeriods, ...benefitPeriods, ...evaluationPeriods],
      benefits,
      levels,
      performance,
      payroll,
      jobs: valuations.map((row) => ({
        value: String(row.jobRoleId),
        label: `${row.jobName} · ${row.departmentName}`,
      })),
    };
  }, []);
  return (
    <section aria-labelledby="operaciones-titulo">
      <PageHeader
        title="Periodos, nómina, beneficios y desempeño"
        description="Estado de los módulos operativos; todas las cifras y decisiones provienen del backend."
      />
      <ReadOnlyBanner />
      <DataState
        loading={loading}
        error={error}
        empty={
          !loading &&
          !error &&
          (data?.payrollPeriods.length ?? 0) === 0 &&
          (data?.allPeriods.length ?? 0) === 0
        }
      />
      {data ? (
        <>
          <Section title="Periodos de nómina">
            <TableContainer sx={{ mb: 2 }}>
              <Table size="small">
                <caption>Periodos de nómina del tenant</caption>
                <TableHead>
                  <TableRow>
                    <TableCell component="th" scope="col">
                      Nombre
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Inicio
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Fin
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Estado
                    </TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.payrollPeriods.map((period) => (
                    <TableRow key={period.id}>
                      <TableCell component="th" scope="row">
                        {period.name}
                      </TableCell>
                      <TableCell>{period.startDate}</TableCell>
                      <TableCell>{period.endDate}</TableCell>
                      <TableCell>{period.status === "Open" ? "Abierto" : "Cerrado"}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Section>
          <Section title="Nómina del periodo más reciente">
            <TableContainer sx={{ mb: 2 }}>
              <Table size="small">
                <caption>Entradas de nómina y factor derivado</caption>
                <TableHead>
                  <TableRow>
                    <TableCell component="th" scope="col">
                      Cargo
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Departamento
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Sueldo base
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Salario mensual
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Paquete anual
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Factor
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Antigüedad
                    </TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.payroll.map((entry) => (
                    <TableRow key={entry.id}>
                      <TableCell component="th" scope="row">
                        {entry.jobName}
                      </TableCell>
                      <TableCell>{entry.departmentName}</TableCell>
                      <TableCell>{money(entry.baseSalary)}</TableCell>
                      <TableCell>{money(entry.monthlySalary)}</TableCell>
                      <TableCell>{money(entry.annualPackage)}</TableCell>
                      <TableCell>
                        {entry.factorOutOfRange ? `${entry.factor} (fuera de rango)` : entry.factor}
                      </TableCell>
                      <TableCell>{entry.tenureYears ?? "—"}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
            {data.payrollPeriods[0] ? (
              <ExportCsvButton kind="payroll" periodId={Number(data.payrollPeriods[0].id)} />
            ) : null}
          </Section>
          <Section title="Beneficios">
            <TableContainer sx={{ mb: 2 }}>
              <Table size="small">
                <caption>Matriz de beneficios con total y diferencia derivados</caption>
                <TableHead>
                  <TableRow>
                    <TableCell component="th" scope="col">
                      Beneficio
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Monto
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Personas
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Frecuencia
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Tipo
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Niveles
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Total
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Diferencia
                    </TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.benefits.map((benefit) => (
                    <TableRow key={benefit.id}>
                      <TableCell component="th" scope="row">
                        {benefit.name}
                      </TableCell>
                      <TableCell>{money(benefit.amount)}</TableCell>
                      <TableCell>{benefit.headcount}</TableCell>
                      <TableCell>{benefit.frequency}</TableCell>
                      <TableCell>{benefit.kind === "Fixed" ? "Fijo" : "Ocasional"}</TableCell>
                      <TableCell>
                        {benefit.levels.length > 0
                          ? benefit.levels.map((level) => level.name).join(", ")
                          : "—"}
                      </TableCell>
                      <TableCell>{money(benefit.total)}</TableCell>
                      <TableCell>{money(benefit.difference)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Section>
          <Section title="Desempeño">
            <TableContainer sx={{ mb: 2 }}>
              <Table size="small">
                <caption>Evaluaciones de desempeño del tenant</caption>
                <TableHead>
                  <TableRow>
                    <TableCell component="th" scope="col">
                      Periodo
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Estado
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Objetivos
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Competencias
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Finalizada
                    </TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.performance.map((evaluation) => (
                    <TableRow key={evaluation.id}>
                      <TableCell component="th" scope="row">
                        {evaluation.periodName}
                      </TableCell>
                      <TableCell>{evaluation.status}</TableCell>
                      <TableCell>{evaluation.objectiveScore ?? "—"}</TableCell>
                      <TableCell>{evaluation.competencyScore ?? "—"}</TableCell>
                      <TableCell>{evaluation.finalizedAtUtc ? "Sí" : "No"}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Section>
          <PeriodPanel periods={data.allPeriods} onChanged={reload} />
          <PayrollPanel
            periods={data.payrollPeriods}
            jobOptions={data.jobs}
            entries={data.payroll}
            onChanged={reload}
          />
          <BenefitPanel
            periods={data.allPeriods}
            benefits={data.benefits}
            levels={data.levels}
            onChanged={reload}
          />
          <BenefitLevelsPanel levels={data.levels} onChanged={reload} />
          <PerformancePanel
            evaluations={data.performance}
            payrollEntries={data.payroll}
            periods={data.allPeriods}
            onChanged={reload}
          />
        </>
      ) : null}
    </section>
  );
}
