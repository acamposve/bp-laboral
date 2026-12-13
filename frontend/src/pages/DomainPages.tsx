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
      <rect width="150" height="16" rx="3" fill="var(--surface-3)" />
      <rect x="0" y="0" width={midPosition * 1.5} height="16" rx="3" fill="var(--accent-100)" />
      <circle cx={midPosition * 1.5} cy="8" r="4" fill="var(--accent-700)" />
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
          <table className="data-table">
            <caption>Cargos de {department.name}</caption>
            <thead>
              <tr>
                <th scope="col">Cargo</th>
                <th scope="col">Reporta a</th>
                <th scope="col">Puntaje</th>
                <th scope="col">Grado</th>
                <th scope="col">Estado</th>
              </tr>
            </thead>
            <tbody>
              {department.jobs.map((job) => (
                <tr key={job.id}>
                  <th scope="row">{job.name}</th>
                  <td>{job.parentName ?? "—"}</td>
                  <td>{job.score ?? "—"}</td>
                  <td>{job.grade ?? "—"}</td>
                  <td>{job.isActive ? "Activo" : "Inactivo"}</td>
                </tr>
              ))}
            </tbody>
          </table>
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
        <table className="data-table">
          <caption>
            Valoración más reciente por cargo; el cálculo se ejecuta en el servidor.
          </caption>
          <thead>
            <tr>
              <th scope="col">Cargo</th>
              <th scope="col">Departamento</th>
              <th scope="col">Categoría</th>
              <th scope="col">Puntaje</th>
              <th scope="col">Grado</th>
              <th scope="col">Procedencia</th>
              <th scope="col">Estado</th>
            </tr>
          </thead>
          <tbody>
            {data.map((row) => (
              <tr key={row.jobRoleId}>
                <th scope="row">{row.jobName}</th>
                <td>{row.departmentName}</td>
                <td>{row.category === "Administrative" ? "Administrativo" : "Taller"}</td>
                <td>
                  <ScoreBar score={row.score} /> {row.score ?? "—"}
                </td>
                <td>{row.grade ?? "—"}</td>
                <td>{row.provenance ?? "Sin valoración"}</td>
                <td>
                  {row.isStale ? "Grado obsoleto" : row.hasValuation ? "Vigente" : "Pendiente"}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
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
          <table className="data-table">
            <caption>Bandas de {band.category}; valores exactos calculados en servidor.</caption>
            <thead>
              <tr>
                <th scope="col">Grado</th>
                <th scope="col">Rango</th>
                <th scope="col">Mínimo</th>
                <th scope="col">Medio</th>
                <th scope="col">Máximo</th>
                <th scope="col">Anual máximo</th>
              </tr>
            </thead>
            <tbody>
              {band.rows.map((row) => (
                <tr key={row.gradeOrdinal}>
                  <th scope="row">{row.gradeOrdinal}</th>
                  <td>
                    <BandBar row={row} />
                  </td>
                  <td>{money(row.monthlyMinimum)}</td>
                  <td>{money(row.monthlyMidpoint)}</td>
                  <td>{money(row.monthlyMaximum)}</td>
                  <td>{money(row.annualMaximum)}</td>
                </tr>
              ))}
            </tbody>
          </table>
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
          <table className="data-table">
            <caption>Resultados por cargo; diferencias y ratios se calculan en servidor.</caption>
            <thead>
              <tr>
                <th scope="col">Cargo</th>
                <th scope="col">Departamento</th>
                <th scope="col">Costo anual</th>
                <th scope="col">Grado</th>
                <th scope="col">Compa-ratio</th>
                <th scope="col">Diferencia absoluta</th>
                <th scope="col">Antigüedad</th>
                <th scope="col">Presupuesto</th>
              </tr>
            </thead>
            <tbody>
              {result.data.rows.map((row) => (
                <tr key={row.jobRoleId}>
                  <th scope="row">{row.jobName}</th>
                  <td>{row.departmentName}</td>
                  <td>{money(row.annualCost)}</td>
                  <td>{row.grade ?? "—"}</td>
                  <td>{row.compaRatio === null ? "n/d" : Number(row.compaRatio).toFixed(2)}</td>
                  <td>{row.absoluteDifference === null ? "n/d" : money(row.absoluteDifference)}</td>
                  <td>{row.tenure}</td>
                  <td>{row.budgetDifference}</td>
                </tr>
              ))}
            </tbody>
          </table>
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
            <table className="data-table">
              <caption>Periodos de nómina del tenant</caption>
              <thead>
                <tr>
                  <th scope="col">Nombre</th>
                  <th scope="col">Inicio</th>
                  <th scope="col">Fin</th>
                  <th scope="col">Estado</th>
                </tr>
              </thead>
              <tbody>
                {data.payrollPeriods.map((period) => (
                  <tr key={period.id}>
                    <th scope="row">{period.name}</th>
                    <td>{period.startDate}</td>
                    <td>{period.endDate}</td>
                    <td>{period.status === "Open" ? "Abierto" : "Cerrado"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Section>
          <Section title="Nómina del periodo más reciente">
            <table className="data-table">
              <caption>Entradas de nómina y factor derivado</caption>
              <thead>
                <tr>
                  <th scope="col">Cargo</th>
                  <th scope="col">Departamento</th>
                  <th scope="col">Sueldo base</th>
                  <th scope="col">Salario mensual</th>
                  <th scope="col">Paquete anual</th>
                  <th scope="col">Factor</th>
                  <th scope="col">Antigüedad</th>
                </tr>
              </thead>
              <tbody>
                {data.payroll.map((entry) => (
                  <tr key={entry.id}>
                    <th scope="row">{entry.jobName}</th>
                    <td>{entry.departmentName}</td>
                    <td>{money(entry.baseSalary)}</td>
                    <td>{money(entry.monthlySalary)}</td>
                    <td>{money(entry.annualPackage)}</td>
                    <td>
                      {entry.factorOutOfRange ? `${entry.factor} (fuera de rango)` : entry.factor}
                    </td>
                    <td>{entry.tenureYears ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            {data.payrollPeriods[0] ? (
              <ExportCsvButton kind="payroll" periodId={Number(data.payrollPeriods[0].id)} />
            ) : null}
          </Section>
          <Section title="Beneficios">
            <table className="data-table">
              <caption>Matriz de beneficios con total y diferencia derivados</caption>
              <thead>
                <tr>
                  <th scope="col">Beneficio</th>
                  <th scope="col">Monto</th>
                  <th scope="col">Personas</th>
                  <th scope="col">Frecuencia</th>
                  <th scope="col">Tipo</th>
                  <th scope="col">Niveles</th>
                  <th scope="col">Total</th>
                  <th scope="col">Diferencia</th>
                </tr>
              </thead>
              <tbody>
                {data.benefits.map((benefit) => (
                  <tr key={benefit.id}>
                    <th scope="row">{benefit.name}</th>
                    <td>{money(benefit.amount)}</td>
                    <td>{benefit.headcount}</td>
                    <td>{benefit.frequency}</td>
                    <td>{benefit.kind === "Fixed" ? "Fijo" : "Ocasional"}</td>
                    <td>
                      {benefit.levels.length > 0
                        ? benefit.levels.map((level) => level.name).join(", ")
                        : "—"}
                    </td>
                    <td>{money(benefit.total)}</td>
                    <td>{money(benefit.difference)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Section>
          <Section title="Desempeño">
            <table className="data-table">
              <caption>Evaluaciones de desempeño del tenant</caption>
              <thead>
                <tr>
                  <th scope="col">Periodo</th>
                  <th scope="col">Estado</th>
                  <th scope="col">Objetivos</th>
                  <th scope="col">Competencias</th>
                  <th scope="col">Finalizada</th>
                </tr>
              </thead>
              <tbody>
                {data.performance.map((evaluation) => (
                  <tr key={evaluation.id}>
                    <th scope="row">{evaluation.periodName}</th>
                    <td>{evaluation.status}</td>
                    <td>{evaluation.objectiveScore ?? "—"}</td>
                    <td>{evaluation.competencyScore ?? "—"}</td>
                    <td>{evaluation.finalizedAtUtc ? "Sí" : "No"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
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
