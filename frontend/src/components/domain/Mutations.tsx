import { useId, useState } from "react";

import {
  assignReportingLine,
  createDepartment,
  createJob,
  deactivateDepartment,
  deactivateJob,
  recalculateValuationGrade,
  saveDescriptionSection,
  saveDetailedValuation,
  saveDirectValuation,
  setDescriptionStatus,
  updateJob,
} from "../../api/commands";
import { getValuationFactors } from "../../api/domain";
import type { OrganizationDepartment, ValuationRow } from "../../api/domain";
import { useMutation } from "../../hooks/useMutation";
import { canWrite, writeBlockReason } from "../../session/access";
import type { Permission } from "../../session/access";
import { useSession } from "../../session/SessionContext";
import { Banner } from "../Status";
import { NumberField, SelectField, TextField, parseIntInput } from "../forms/Fields";

import type { ReactNode } from "react";

/** Reference data for the section picker; the server validates the pair (category, section). */
const DESCRIPTION_SECTIONS = [
  { value: "1", label: "Propósito" },
  { value: "2", label: "Funciones" },
  { value: "3", label: "Actividades" },
  { value: "4", label: "Competencias" },
  { value: "5", label: "Requisitos" },
  { value: "6", label: "Ambiente de trabajo" },
  { value: "7", label: "Riesgos" },
  { value: "8", label: "Aprobaciones" },
];

const CATEGORY_OPTIONS = [
  { value: "1", label: "Administrativo" },
  { value: "2", label: "Taller" },
];

type PanelProps = {
  title: string;
  description: string;
  permission: Permission;
  children: ReactNode;
};

/**
 * Write surface for one module. The panel renders the controls only when the session holds the
 * module's `*.Manage` permission *and* the tenant is writable; a reference/read-only tenant
 * (`83`, `0`, `1`) sees an explicit explanation instead of a disabled form, and the server
 * rejects the request anyway (A-003/D-06 fail-closed).
 */
export function WritePanel({ title, description, permission, children }: PanelProps) {
  const { session } = useSession();
  const headingId = useId();
  const allowed = canWrite(session, permission);

  return (
    <section className="panel" aria-labelledby={headingId} style={{ marginTop: "1rem" }}>
      <h2 className="panel-title" id={headingId}>
        {title}
      </h2>
      <p className="field-hint">{description}</p>
      {allowed ? (
        children
      ) : (
        <p className="field-hint" role="status">
          {writeBlockReason(session)}
        </p>
      )}
    </section>
  );
}

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

function SubmitButton({ pending, children }: { pending: boolean; children: ReactNode }) {
  return (
    <button className="button" type="submit" disabled={pending} aria-busy={pending}>
      {pending ? "Guardando…" : children}
    </button>
  );
}

/** Flattens the organization tree into the selectable jobs of the tenant. */
export function jobOptions(
  departments: OrganizationDepartment[],
): { value: string; label: string }[] {
  return departments.flatMap((department) =>
    department.jobs.map((job) => ({
      value: String(job.id),
      label: `${job.name} · ${department.name}`,
    })),
  );
}

// ---------------------------------------------------------------- departments

export function DepartmentPanel({
  departments,
  onChanged,
}: {
  departments: OrganizationDepartment[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [name, setName] = useState("");
  const [category, setCategory] = useState("1");
  const [target, setTarget] = useState("");
  const [nameError, setNameError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (name.trim().length === 0) {
      setNameError("El nombre del departamento es obligatorio.");
      return;
    }
    setNameError(null);
    const created = await mutation.run(
      () => createDepartment({ name: name.trim(), category: Number(category) }),
      "Departamento creado.",
    );
    if (created) {
      setName("");
      onChanged();
    }
  }

  async function deactivate() {
    const id = parseIntInput(target);
    if (id === null) return;
    const result = await mutation.run(() => deactivateDepartment(id), "Departamento desactivado.");
    if (result) {
      setTarget("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Alta de departamentos"
      description="Alta y desactivación de departamentos del tenant activo. La categoría es inmutable después del alta."
      permission="Departments.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={submit} noValidate>
        <TextField
          label="Nombre del departamento"
          value={name}
          onChange={setName}
          required
          maxLength={200}
          error={nameError ?? undefined}
          disabled={mutation.pending}
        />
        <SelectField
          label="Categoría"
          value={category}
          onChange={setCategory}
          options={CATEGORY_OPTIONS}
          required
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Crear departamento</SubmitButton>
      </form>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          void deactivate();
        }}
        style={{ marginTop: "1rem" }}
      >
        <SelectField
          label="Desactivar departamento"
          value={target}
          onChange={setTarget}
          options={[
            { value: "", label: "Seleccione un departamento" },
            ...departments.map((department) => ({
              value: String(department.id),
              label: department.name,
            })),
          ]}
          disabled={mutation.pending || departments.length === 0}
        />
        <button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || target === ""}
        >
          Desactivar
        </button>
      </form>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- jobs

export function JobPanel({
  departments,
  onChanged,
}: {
  departments: OrganizationDepartment[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [departmentId, setDepartmentId] = useState("");
  const [name, setName] = useState("");
  const [score, setScore] = useState("");
  const [grade, setGrade] = useState("");
  const [errors, setErrors] = useState<{ departmentId?: string; name?: string; score?: string }>(
    {},
  );
  const [target, setTarget] = useState("");

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors: { departmentId?: string; name?: string; score?: string } = {};
    if (departmentId === "") nextErrors.departmentId = "Seleccione un departamento.";
    if (name.trim().length === 0) nextErrors.name = "El nombre del cargo es obligatorio.";
    const parsedScore = score.trim() === "" ? null : parseIntInput(score);
    if (score.trim() !== "" && parsedScore === null)
      nextErrors.score = "El puntaje debe ser un número entero.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    const created = await mutation.run(
      () =>
        createJob({
          departmentId: Number(departmentId),
          name: name.trim(),
          score: parsedScore,
          grade: grade.trim() === "" ? null : grade.trim(),
        }),
      "Cargo creado.",
    );
    if (created) {
      setName("");
      setScore("");
      setGrade("");
      onChanged();
    }
  }

  async function deactivate() {
    const id = parseIntInput(target);
    if (id === null) return;
    const result = await mutation.run(() => deactivateJob(id), "Cargo desactivado.");
    if (result) {
      setTarget("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Alta de cargos"
      description="Alta y desactivación de cargos. El grado canónico se deriva en el servidor (D-02); el grado escrito aquí es solo procedencia."
      permission="Jobs.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={submit} noValidate>
        <SelectField
          label="Departamento"
          value={departmentId}
          onChange={setDepartmentId}
          options={[
            { value: "", label: "Seleccione un departamento" },
            ...departments.map((department) => ({
              value: String(department.id),
              label: department.name,
            })),
          ]}
          required
          error={errors.departmentId}
          disabled={mutation.pending || departments.length === 0}
        />
        <TextField
          label="Nombre del cargo"
          value={name}
          onChange={setName}
          required
          maxLength={200}
          error={errors.name}
          disabled={mutation.pending}
        />
        <NumberField
          label="Puntaje (opcional)"
          hint="Entero entre 0 y 1000."
          value={score}
          onChange={setScore}
          min={0}
          max={1000}
          step="1"
          error={errors.score}
          disabled={mutation.pending}
        />
        <TextField
          label="Grado de procedencia (opcional)"
          value={grade}
          onChange={setGrade}
          maxLength={50}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Crear cargo</SubmitButton>
      </form>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          void deactivate();
        }}
        style={{ marginTop: "1rem" }}
      >
        <SelectField
          label="Desactivar cargo"
          value={target}
          onChange={setTarget}
          options={[{ value: "", label: "Seleccione un cargo" }, ...jobOptions(departments)]}
          disabled={mutation.pending}
        />
        <button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || target === ""}
        >
          Desactivar
        </button>
      </form>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- descriptions

export function DescriptionPanel({
  departments,
  onChanged,
}: {
  departments: OrganizationDepartment[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [jobId, setJobId] = useState("");
  const [section, setSection] = useState("1");
  const [items, setItems] = useState("");
  const [linesError, setLinesError] = useState<string | null>(null);

  function texts(): string[] {
    return items
      .split("\n")
      .map((line) => line.trim())
      .filter((line) => line.length > 0);
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedJobId = parseIntInput(jobId);
    const payload = texts();
    if (payload.length === 0) {
      setLinesError("Escriba al menos un elemento, uno por línea.");
      return;
    }
    if (parsedJobId === null) {
      setLinesError("Seleccione un cargo.");
      return;
    }
    setLinesError(null);
    const result = await mutation.run(
      () => saveDescriptionSection(parsedJobId, Number(section), payload),
      "Sección de descripción guardada.",
    );
    if (result) onChanged();
  }

  async function setStatus(status: "complete" | "draft") {
    const parsedJobId = parseIntInput(jobId);
    if (parsedJobId === null) return;
    const result = await mutation.run(
      () => setDescriptionStatus(parsedJobId, status),
      status === "complete"
        ? "Descripción marcada como completa."
        : "Descripción devuelta a borrador.",
    );
    if (result) onChanged();
  }

  return (
    <WritePanel
      title="Descripciones de cargo"
      description="Cada sección se reemplaza de forma atómica. El estado borrador/completo es explícito y nunca se deduce."
      permission="Jobs.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={submit} noValidate>
        <SelectField
          label="Cargo"
          value={jobId}
          onChange={setJobId}
          options={[{ value: "", label: "Seleccione un cargo" }, ...jobOptions(departments)]}
          required
          disabled={mutation.pending}
        />
        <SelectField
          label="Sección"
          value={section}
          onChange={setSection}
          options={DESCRIPTION_SECTIONS}
          required
          disabled={mutation.pending}
        />
        <div className="field">
          <label className="field-label" htmlFor="descripcion-items">
            Elementos <span aria-hidden="true">*</span>
          </label>
          <p className="field-hint" id="descripcion-items-hint">
            Un elemento por línea. El texto se guarda como texto plano.
          </p>
          <textarea
            id="descripcion-items"
            className="text-input"
            rows={5}
            value={items}
            required
            aria-required
            aria-invalid={linesError ? true : undefined}
            aria-describedby={
              linesError
                ? "descripcion-items-hint descripcion-items-error"
                : "descripcion-items-hint"
            }
            disabled={mutation.pending}
            onChange={(event) => setItems(event.target.value)}
          />
          {linesError ? (
            <p className="field-error" id="descripcion-items-error" role="alert">
              {linesError}
            </p>
          ) : null}
        </div>
        <SubmitButton pending={mutation.pending}>Guardar sección</SubmitButton>
      </form>
      <div style={{ marginTop: "1rem" }}>
        <button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending || jobId === ""}
          onClick={() => void setStatus("complete")}
        >
          Marcar completa
        </button>{" "}
        <button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending || jobId === ""}
          onClick={() => void setStatus("draft")}
        >
          Volver a borrador
        </button>
      </div>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- valuation

export function ValuationPanel({
  rows,
  onChanged,
}: {
  rows: ValuationRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [jobRoleId, setJobRoleId] = useState("");
  const [score, setScore] = useState("");
  const [acreditacion, setAcreditacion] = useState(false);
  const [scoreError, setScoreError] = useState<string | null>(null);

  const [staleTarget, setStaleTarget] = useState("");

  const [factorsJobId, setFactorsJobId] = useState("");
  const [factorNames, setFactorNames] = useState<string[]>([]);
  const [factorValues, setFactorValues] = useState<Record<string, string>>({});
  const [factorsError, setFactorsError] = useState<string | null>(null);

  const selected = rows.find((row) => String(row.jobRoleId) === jobRoleId);
  const staleRows = rows.filter(
    (row) => row.isStale && row.valuationId !== null && row.valuationId !== undefined,
  );

  async function submitDirect(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedJobRoleId = parseIntInput(jobRoleId);
    const parsedScore = parseIntInput(score);
    if (parsedJobRoleId === null) {
      setScoreError("Seleccione un cargo.");
      return;
    }
    if (parsedScore === null) {
      setScoreError("El puntaje debe ser un número entero entre 0 y 1000.");
      return;
    }
    setScoreError(null);
    const result = await mutation.run(
      () => saveDirectValuation(parsedJobRoleId, { score: parsedScore, acreditacion }),
      "Valoración directa guardada; el grado lo derivó el servidor.",
    );
    if (result) onChanged();
  }

  async function recalculate() {
    const valuationId = parseIntInput(staleTarget);
    if (valuationId === null) return;
    const result = await mutation.run(
      () => recalculateValuationGrade(valuationId),
      "Grado recalculado contra la escala vigente.",
    );
    if (result) {
      setStaleTarget("");
      onChanged();
    }
  }

  async function loadFactors() {
    if (factorsJobId === "") {
      setFactorsError("Seleccione un cargo para cargar sus factores.");
      return;
    }
    const row = rows.find((candidate) => String(candidate.jobRoleId) === factorsJobId);
    if (!row) return;
    setFactorsError(null);
    try {
      const names = await getValuationFactors(row.category === "Workshop" ? 2 : 1);
      setFactorNames(names);
      setFactorValues(Object.fromEntries(names.map((name) => [name, ""])));
    } catch (cause) {
      setFactorsError(
        cause instanceof Error ? cause.message : "No se pudieron cargar los factores.",
      );
    }
  }

  async function submitDetailed(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedJobRoleId = parseIntInput(factorsJobId);
    if (parsedJobRoleId === null) {
      setFactorsError("Seleccione un cargo.");
      return;
    }
    const factors: Record<string, number | null> = {};
    for (const name of factorNames) {
      const raw = factorValues[name] ?? "";
      factors[name] = raw.trim() === "" ? null : parseIntInput(raw);
    }
    setFactorsError(null);
    const result = await mutation.run(
      () => saveDetailedValuation(parsedJobRoleId, { factors, acreditacion }),
      "Valoración detallada guardada con el puntaje canónico del servidor.",
    );
    if (result) onChanged();
  }

  return (
    <WritePanel
      title="Valoración de cargos"
      description="El puntaje canónico se calcula en el servidor (14 factores administrativos o 12 de taller). La acreditación es un indicador independiente y no suma al puntaje."
      permission="Valuation.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />

      <h3 className="panel-title">Valoración directa</h3>
      <form onSubmit={submitDirect} noValidate>
        <SelectField
          label="Cargo"
          value={jobRoleId}
          onChange={setJobRoleId}
          options={[
            { value: "", label: "Seleccione un cargo" },
            ...rows.map((row) => ({
              value: String(row.jobRoleId),
              label: `${row.jobName} · ${row.departmentName}`,
            })),
          ]}
          required
          disabled={mutation.pending}
        />
        <NumberField
          label="Puntaje directo"
          hint={
            selected
              ? `Categoría ${selected.category === "Workshop" ? "taller" : "administrativa"}; entero entre 0 y 1000.`
              : "Entero entre 0 y 1000."
          }
          value={score}
          onChange={setScore}
          min={0}
          max={1000}
          step="1"
          required
          error={scoreError ?? undefined}
          disabled={mutation.pending}
        />
        <div className="field">
          <label className="field-label" htmlFor="valoracion-acreditacion">
            <input
              id="valoracion-acreditacion"
              type="checkbox"
              checked={acreditacion}
              disabled={mutation.pending}
              onChange={(event) => setAcreditacion(event.target.checked)}
            />{" "}
            Acreditación
          </label>
          <p className="field-hint">Indicador booleano separado del puntaje.</p>
        </div>
        <SubmitButton pending={mutation.pending}>Guardar valoración directa</SubmitButton>
      </form>

      <h3 className="panel-title" style={{ marginTop: "1.5rem" }}>
        Valoración detallada por factores
      </h3>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          void loadFactors();
        }}
      >
        <SelectField
          label="Cargo a valorar por factores"
          value={factorsJobId}
          onChange={setFactorsJobId}
          options={[
            { value: "", label: "Seleccione un cargo" },
            ...rows.map((row) => ({
              value: String(row.jobRoleId),
              label: `${row.jobName} · ${row.departmentName}`,
            })),
          ]}
          disabled={mutation.pending}
        />
        <button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || factorsJobId === ""}
        >
          Cargar factores
        </button>
      </form>
      {factorsError ? <Banner tone="error">{factorsError}</Banner> : null}
      {factorNames.length > 0 ? (
        <form onSubmit={submitDetailed} noValidate style={{ marginTop: "1rem" }}>
          <p className="field-hint">
            Deje un factor vacío para no incluirlo en el puntaje. Los factores no válidos los
            rechaza el servidor.
          </p>
          {factorNames.map((name) => (
            <NumberField
              key={name}
              label={name}
              value={factorValues[name] ?? ""}
              onChange={(value) => setFactorValues((current) => ({ ...current, [name]: value }))}
              min={0}
              max={100}
              step="1"
              disabled={mutation.pending}
            />
          ))}
          <SubmitButton pending={mutation.pending}>Guardar valoración detallada</SubmitButton>
        </form>
      ) : null}

      <h3 className="panel-title" style={{ marginTop: "1.5rem" }}>
        Grados obsoletos
      </h3>
      <p className="field-hint">
        {staleRows.length === 0
          ? "No hay grados obsoletos: todas las valoraciones vigentes coinciden con la escala actual."
          : `${staleRows.length} valoración(es) con grado obsoleto. El recálculo deriva el grado de la escala vigente (D-03).`}
      </p>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          void recalculate();
        }}
      >
        <SelectField
          label="Valoración obsoleta"
          value={staleTarget}
          onChange={setStaleTarget}
          options={[
            { value: "", label: "Seleccione una valoración" },
            ...staleRows.map((row) => ({
              value: String(row.valuationId),
              label: `${row.jobName} · grado ${row.grade ?? "n/d"}`,
            })),
          ]}
          disabled={mutation.pending || staleRows.length === 0}
        />
        <button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || staleTarget === ""}
        >
          Recalcular grado
        </button>
      </form>
    </WritePanel>
  );
}

/** Renames and re-scores a job; kept separate so the create form stays a single purpose. */
export function JobUpdatePanel({
  departments,
  onChanged,
}: {
  departments: OrganizationDepartment[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [jobId, setJobId] = useState("");
  const [name, setName] = useState("");
  const [score, setScore] = useState("");
  const [parent, setParent] = useState("");

  async function save(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedJobId = parseIntInput(jobId);
    if (parsedJobId === null) return;
    const parsedScore = score.trim() === "" ? undefined : parseIntInput(score);
    const result = await mutation.run(
      () =>
        updateJob(parsedJobId, {
          name: name.trim() === "" ? undefined : name.trim(),
          score: parsedScore,
        }),
      "Cargo actualizado.",
    );
    if (result) {
      setJobId("");
      setName("");
      setScore("");
      onChanged();
    }
  }

  async function saveParent(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedJobId = parseIntInput(jobId);
    if (parsedJobId === null) return;
    const parentId = parent === "" ? null : parseIntInput(parent);
    const result = await mutation.run(
      () => assignReportingLine(parsedJobId, parentId),
      "Línea de reporte actualizada.",
    );
    if (result) {
      setParent("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Edición de cargos y línea de reporte"
      description="Renombrar, ajustar el puntaje y definir el cargo superior. El servidor rechaza cargos de otro tenant, auto-referencias y ciclos."
      permission="Jobs.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <SelectField
        label="Cargo a editar"
        value={jobId}
        onChange={setJobId}
        options={[{ value: "", label: "Seleccione un cargo" }, ...jobOptions(departments)]}
        disabled={mutation.pending}
      />
      <form onSubmit={save} noValidate>
        <TextField
          label="Nuevo nombre (opcional)"
          value={name}
          onChange={setName}
          maxLength={200}
          disabled={mutation.pending || jobId === ""}
        />
        <NumberField
          label="Nuevo puntaje (opcional)"
          value={score}
          onChange={setScore}
          min={0}
          max={1000}
          step="1"
          disabled={mutation.pending || jobId === ""}
        />
        <SubmitButton pending={mutation.pending}>Guardar cambios</SubmitButton>
      </form>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          void saveParent(event);
        }}
        style={{ marginTop: "1rem" }}
      >
        <SelectField
          label="Cargo superior"
          hint="Deje «Sin cargo superior» para dejar el cargo en la raíz."
          value={parent}
          onChange={setParent}
          options={[{ value: "", label: "Sin cargo superior" }, ...jobOptions(departments)]}
          disabled={mutation.pending || jobId === ""}
        />
        <button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || jobId === ""}
        >
          Guardar línea de reporte
        </button>
      </form>
    </WritePanel>
  );
}
