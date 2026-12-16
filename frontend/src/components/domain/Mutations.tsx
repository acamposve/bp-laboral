import { Hint } from "../ui/Text";
import { Button } from "../ui/Button";
import { useState } from "react";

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
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";

import { Banner } from "../Status";
import { FormGrid, FormItem } from "../ui/FormGrid";
import { FormDrawer } from "../ui/FormDrawer";
import { MutationFeedback, SubmitButton as SharedSubmitButton } from "../ui/MutationFeedback";
import {
  CheckboxField,
  NumberField,
  SelectField,
  TextAreaField,
  TextField,
  parseIntInput,
} from "../forms/Fields";

import { PanelCard } from "../ui/PanelCard";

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
  /** Optional DOM id so other screens can scroll/focus this panel (e.g. empty-state CTA). */
  id?: string;
  children: ReactNode;
};

/**
 * Write surface for one module. The panel renders the controls only when the session holds the
 * module's `*.Manage` permission *and* the tenant is writable; a reference/read-only tenant
 * (`83`, `0`, `1`) sees an explicit explanation instead of a disabled form, and the server
 * rejects the request anyway (A-003/D-06 fail-closed).
 */
export function WritePanel({ title, description, permission, id, children }: PanelProps) {
  const { session } = useSession();
  const allowed = canWrite(session, permission);

  return (
    <PanelCard title={title} description={description} headingId={id}>
      {allowed ? children : <Hint role="status">{writeBlockReason(session)}</Hint>}
    </PanelCard>
  );
}

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return <MutationFeedback error={error} success={success} />;
}

function SubmitButton({ pending, children }: { pending: boolean; children: ReactNode }) {
  return (
    <SharedSubmitButton pending={pending}>{children}</SharedSubmitButton>
  );
}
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
  onChanged,
}: {
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [name, setName] = useState("");
  const [category, setCategory] = useState("1");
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

  return (
    <>
      <WritePanel
        title="Alta de departamentos"
        description="La categoría queda inmutable después del alta."
        permission="Departments.Manage"
      >
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          + Nuevo departamento
        </Button>
      </WritePanel>
      <FormDrawer
        open={open}
        title="Nuevo departamento"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Crear departamento"
        error={mutation.error}
        success={mutation.success}
      >
        <FormGrid columns={2}>
          <FormItem span={2}>
            <TextField
              label="Nombre del departamento"
              value={name}
              onChange={setName}
              required
              maxLength={200}
              error={nameError ?? undefined}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem span={2}>
            <SelectField
              label="Categoría"
              value={category}
              onChange={setCategory}
              options={CATEGORY_OPTIONS}
              required
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
      </FormDrawer>
    </>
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
  const [open, setOpen] = useState(false);
  const [departmentId, setDepartmentId] = useState("");
  const [name, setName] = useState("");
  const [score, setScore] = useState("");
  const [grade, setGrade] = useState("");
  const [errors, setErrors] = useState<{ departmentId?: string; name?: string; score?: string }>(
    {},
  );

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

  return (
    <>
      <WritePanel
        title="Alta de cargos"
        description="El grado canónico se deriva en el servidor (D-02); el grado escrito aquí es solo procedencia."
        permission="Jobs.Manage"
      >
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          + Nuevo cargo
        </Button>
      </WritePanel>
      <FormDrawer
        open={open}
        title="Nuevo cargo"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Crear cargo"
        error={mutation.error}
        success={mutation.success}
      >
        <FormGrid columns={2}>
          <FormItem span={2}>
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
          </FormItem>
          <FormItem span={2}>
            <TextField
              label="Nombre del cargo"
              value={name}
              onChange={setName}
              required
              maxLength={200}
              error={errors.name}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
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
          </FormItem>
          <FormItem>
            <TextField
              label="Grado de procedencia (opcional)"
              value={grade}
              onChange={setGrade}
              maxLength={50}
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
      </FormDrawer>
    </>
  );
}

export function DepartmentRowActions({
  department,
  onChanged,
}: {
  department: OrganizationDepartment;
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const { session } = useSession();

  async function deactivate() {
    const result = await mutation.run(
      () => deactivateDepartment(Number(department.id)),
      "Departamento desactivado.",
    );
    if (result) onChanged();
  }

  if (!canWrite(session, "Departments.Manage")) return null;
  return (
    <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
      {department.isActive ? (
        <Button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending}
          aria-busy={mutation.pending}
          onClick={() => void deactivate()}
        >
          Desactivar
        </Button>
      ) : null}
      <Feedback error={mutation.error} success={mutation.success} />
    </Box>
  );
}

export function JobRowActions({
  job,
  departments,
  onChanged,
}: {
  job: OrganizationDepartment["jobs"][number];
  departments: OrganizationDepartment[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const { session } = useSession();
  const [mode, setMode] = useState<"edit" | "report" | null>(null);
  const [name, setName] = useState(job.name);
  const [score, setScore] = useState(job.score === null ? "" : String(job.score));
  const [parent, setParent] = useState(
    job.parentJobId === null ? "" : String(job.parentJobId),
  );
  const [fieldError, setFieldError] = useState<string | null>(null);
  const allowed = canWrite(session, "Jobs.Manage");

  function open(modeToOpen: "edit" | "report") {
    setName(job.name);
    setScore(job.score === null ? "" : String(job.score));
    setParent(job.parentJobId === null ? "" : String(job.parentJobId));
    setFieldError(null);
    setMode(modeToOpen);
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (mode === "edit") {
      const parsedScore = score.trim() === "" ? undefined : parseIntInput(score);
      if (score.trim() !== "" && parsedScore === null) {
        setFieldError("El puntaje debe ser un número entero.");
        return;
      }
      const updated = await mutation.run(
        () =>
          updateJob(Number(job.id), {
            name: name.trim() === "" ? undefined : name.trim(),
            score: parsedScore,
          }),
        "Cargo actualizado.",
      );
      if (updated) onChanged();
      return;
    }

    if (mode === "report") {
      const parentId = parent === "" ? null : parseIntInput(parent);
      if (parent !== "" && parentId === null) {
        setFieldError("Seleccione un cargo superior válido.");
        return;
      }
      const updated = await mutation.run(
        () => assignReportingLine(Number(job.id), parentId),
        "Línea de reporte actualizada.",
      );
      if (updated) onChanged();
    }
  }

  async function deactivate() {
    const result = await mutation.run(() => deactivateJob(Number(job.id)), "Cargo desactivado.");
    if (result) onChanged();
  }

  if (!allowed) return null;
  return (
    <>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        <Button className="button button-secondary" type="button" onClick={() => open("edit")}>
          Editar
        </Button>
        {job.isActive ? (
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending}
            onClick={() => void deactivate()}
          >
            Desactivar
          </Button>
        ) : null}
        <Button className="button button-secondary" type="button" onClick={() => open("report")}>
          Línea de reporte
        </Button>
      </Box>
      <FormDrawer
        open={mode !== null}
        title={mode === "report" ? `Línea de reporte · ${job.name}` : `Editar cargo · ${job.name}`}
        onClose={() => setMode(null)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        error={mutation.error}
        success={mutation.success}
      >
        {mode === "edit" ? (
          <FormGrid columns={2}>
            <FormItem span={2}>
              <TextField
                label="Nombre del cargo"
                value={name}
                onChange={setName}
                maxLength={200}
                disabled={mutation.pending}
              />
            </FormItem>
            <FormItem>
              <NumberField
                label="Puntaje"
                value={score}
                onChange={setScore}
                min={0}
                max={1000}
                step="1"
                error={fieldError ?? undefined}
                disabled={mutation.pending}
              />
            </FormItem>
          </FormGrid>
        ) : (
          <SelectField
            label="Cargo superior"
            hint="Deje «Sin cargo superior» para dejar el cargo en la raíz."
            value={parent}
            onChange={setParent}
            options={[
              { value: "", label: "Sin cargo superior" },
              ...jobOptions(departments).filter((option) => option.value !== String(job.id)),
            ]}
            disabled={mutation.pending}
            error={fieldError ?? undefined}
          />
        )}
      </FormDrawer>
    </>
  );
}

// ---------------------------------------------------------------- descriptions

export function DescriptionPanel({
  departments,
  onChanged,
  initialJobId = "",
}: {
  departments: OrganizationDepartment[];
  onChanged: () => void;
  initialJobId?: string;
}) {
  const mutation = useMutation();
  const { session } = useSession();
  const [open, setOpen] = useState(false);
  const [jobId, setJobId] = useState(initialJobId);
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
    <>
      {canWrite(session, "Jobs.Manage") ? (
        <Button className="button button-secondary" type="button" onClick={() => setOpen(true)}>
          Editar descripción
        </Button>
      ) : null}
      <FormDrawer
        open={open}
        title="Descripción de cargo"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        error={mutation.error}
        success={mutation.success}
      >
        <SelectField
          label="Cargo"
          value={jobId}
          onChange={setJobId}
          options={[{ value: "", label: "Seleccione un cargo" }, ...jobOptions(departments)]}
          required
          disabled={mutation.pending || initialJobId !== ""}
        />
        <SelectField
          label="Sección"
          value={section}
          onChange={setSection}
          options={DESCRIPTION_SECTIONS}
          required
          disabled={mutation.pending}
        />
        <TextAreaField
          label="Elementos"
          hint="Un elemento por línea. El texto se guarda como texto plano."
          rows={5}
          value={items}
          required
          error={linesError ?? undefined}
          disabled={mutation.pending}
          onChange={setItems}
        />
        <Box sx={{ mt: 2, display: "flex", gap: 1, flexWrap: "wrap" }}>
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending || jobId === ""}
            onClick={() => void setStatus("complete")}
          >
            Marcar completa
          </Button>
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending || jobId === ""}
            onClick={() => void setStatus("draft")}
          >
            Volver a borrador
          </Button>
        </Box>
      </FormDrawer>
    </>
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

      <Typography variant="h6" component="h3" sx={{ mb: 1.5 }}>
        Valoración directa
      </Typography>
      <Box component="form" onSubmit={submitDirect} noValidate>
        <FormGrid columns={2}>
          <FormItem>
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
          </FormItem>
          <FormItem>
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
          </FormItem>
          <FormItem span={2}>
            <CheckboxField
              label="Acreditación"
              checked={acreditacion}
              onChange={setAcreditacion}
              hint="Indicador booleano separado del puntaje."
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
        <SubmitButton pending={mutation.pending}>Guardar valoración directa</SubmitButton>
      </Box>

      <Typography variant="h6" component="h3" sx={{ mt: 3, mb: 1.5 }}>
        Valoración detallada por factores
      </Typography>
      <Box
        component="form"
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
        <Button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || factorsJobId === ""}
        >
          Cargar factores
        </Button>
      </Box>
      {factorsError ? <Banner tone="error">{factorsError}</Banner> : null}
      {factorNames.length > 0 ? (
        <Box component="form" onSubmit={submitDetailed} noValidate sx={{ mt: 2 }}>
          <Hint>
            Deje un factor vacío para no incluirlo en el puntaje. Los factores no válidos los
            rechaza el servidor.
          </Hint>
          <FormGrid columns={3}>
            {factorNames.map((name) => (
              <FormItem key={name}>
                <NumberField
                  label={name}
                  value={factorValues[name] ?? ""}
                  onChange={(value) => setFactorValues((current) => ({ ...current, [name]: value }))}
                  min={0}
                  max={100}
                  step="1"
                  disabled={mutation.pending}
                />
              </FormItem>
            ))}
          </FormGrid>
          <SubmitButton pending={mutation.pending}>Guardar valoración detallada</SubmitButton>
        </Box>
      ) : null}

      <Typography variant="h6" component="h3" sx={{ mt: 3, mb: 1.5 }}>
        Grados obsoletos
      </Typography>
      <Hint>
        {staleRows.length === 0
          ? "No hay grados obsoletos: todas las valoraciones vigentes coinciden con la escala actual."
          : `${staleRows.length} valoración(es) con grado obsoleto. El recálculo deriva el grado de la escala vigente (D-03).`}
      </Hint>
      <Box
        component="form"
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
        <Button
          className="button button-secondary"
          type="submit"
          disabled={mutation.pending || staleTarget === ""}
        >
          Recalcular grado
        </Button>
      </Box>
    </WritePanel>
  );
}

export function ValuationRowActions({
  row,
  onChanged,
}: {
  row: ValuationRow;
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const { session } = useSession();
  const [mode, setMode] = useState<"value" | "recalculate" | null>(null);
  const [method, setMethod] = useState<"direct" | "factors">("direct");
  const [score, setScore] = useState(row.score === null ? "" : String(row.score));
  const [acreditacion, setAcreditacion] = useState(false);
  const [factorNames, setFactorNames] = useState<string[]>([]);
  const [factorValues, setFactorValues] = useState<Record<string, string>>({});
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [factorsLoading, setFactorsLoading] = useState(false);
  const allowed = canWrite(session, "Valuation.Manage");

  async function selectMethod(value: string) {
    setMethod(value === "factors" ? "factors" : "direct");
    setFieldError(null);
    if (value !== "factors") return;
    setFactorsLoading(true);
    try {
      const names = await getValuationFactors(row.category === "Workshop" ? 2 : 1);
      setFactorNames(names);
      setFactorValues(Object.fromEntries(names.map((name) => [name, ""])));
    } catch (cause) {
      setFieldError(cause instanceof Error ? cause.message : "No se pudieron cargar los factores.");
    } finally {
      setFactorsLoading(false);
    }
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (factorsLoading) return;
    if (mode === "recalculate") {
      if (row.valuationId === null || row.valuationId === undefined) return;
      const updated = await mutation.run(
        () => recalculateValuationGrade(Number(row.valuationId)),
        "Grado recalculado contra la escala vigente.",
      );
      if (updated) onChanged();
      return;
    }

    if (method === "direct") {
      const parsedScore = parseIntInput(score);
      if (parsedScore === null || parsedScore < 0 || parsedScore > 1000) {
        setFieldError("El puntaje debe ser un número entero entre 0 y 1000.");
        return;
      }
      setFieldError(null);
      const updated = await mutation.run(
        () => saveDirectValuation(Number(row.jobRoleId), { score: parsedScore, acreditacion }),
        "Valoración directa guardada; el grado lo derivó el servidor.",
      );
      if (updated) onChanged();
      return;
    }

    if (factorNames.length === 0) {
      setFieldError("No hay factores cargados para esta categoría.");
      return;
    }

    const factors: Record<string, number | null> = {};
    for (const name of factorNames) {
      const raw = factorValues[name] ?? "";
      const parsed = raw.trim() === "" ? null : parseIntInput(raw);
      if (raw.trim() !== "" && (parsed === null || parsed < 0 || parsed > 100)) {
        setFieldError(`El factor «${name}» debe ser un entero entre 0 y 100.`);
        return;
      }
      factors[name] = parsed;
    }
    setFieldError(null);
    const updated = await mutation.run(
      () => saveDetailedValuation(Number(row.jobRoleId), { factors, acreditacion }),
      "Valoración detallada guardada con el puntaje canónico del servidor.",
    );
    if (updated) onChanged();
  }

  if (!allowed) return null;
  return (
    <>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        <Button
          className="button button-secondary"
          type="button"
          onClick={() => {
            setScore(row.score === null ? "" : String(row.score));
            setMethod("direct");
            setFactorNames([]);
            setFieldError(null);
            setMode("value");
          }}
        >
          Valorar
        </Button>
        {row.isStale && row.valuationId !== null ? (
          <Button
            className="button button-secondary"
            type="button"
            onClick={() => {
              setFieldError(null);
              setMode("recalculate");
            }}
          >
            Recalcular grado
          </Button>
        ) : null}
      </Box>
      <FormDrawer
        open={mode !== null}
        title={
          mode === "recalculate"
            ? `Recalcular grado · ${row.jobName}`
            : `Valorar cargo · ${row.jobName}`
        }
        onClose={() => setMode(null)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending || factorsLoading}
        saveLabel={mode === "recalculate" ? "Recalcular grado" : "Guardar valoración"}
        error={mutation.error}
        success={mutation.success}
      >
        {mode === "recalculate" ? (
          <Hint>
            Se volverá a derivar el grado de esta valoración contra la escala salarial vigente.
          </Hint>
        ) : (
          <>
            <SelectField
              label="Método de valoración"
              value={method}
              onChange={(value) => void selectMethod(value)}
              options={[
                { value: "direct", label: "Puntaje directo" },
                { value: "factors", label: "Por factores" },
              ]}
              disabled={mutation.pending}
            />
            {method === "direct" ? (
              <>
                <NumberField
                  label="Puntaje directo"
                  hint={`Categoría ${row.category === "Workshop" ? "taller" : "administrativa"}; entero entre 0 y 1000.`}
                  value={score}
                  onChange={setScore}
                  min={0}
                  max={1000}
                  step="1"
                  required
                  disabled={mutation.pending}
                />
                <CheckboxField
                  label="Acreditación"
                  checked={acreditacion}
                  onChange={setAcreditacion}
                  hint="Indicador booleano separado del puntaje."
                  disabled={mutation.pending}
                />
              </>
            ) : factorNames.length > 0 ? (
              <>
                <Hint>
                  Deje un factor vacío para no incluirlo en el puntaje. El cálculo canónico lo
                  realiza el servidor.
                </Hint>
                <FormGrid columns={2}>
                  {factorNames.map((name) => (
                    <FormItem key={name}>
                      <NumberField
                        label={name}
                        value={factorValues[name] ?? ""}
                        onChange={(value) =>
                          setFactorValues((current) => ({ ...current, [name]: value }))
                        }
                        min={0}
                        max={100}
                        step="1"
                        disabled={mutation.pending}
                      />
                    </FormItem>
                  ))}
                </FormGrid>
                <CheckboxField
                  label="Acreditación"
                  checked={acreditacion}
                  onChange={setAcreditacion}
                  hint="Indicador booleano separado del puntaje."
                  disabled={mutation.pending}
                />
              </>
            ) : (
              <Hint>Cargando factores de valoración…</Hint>
            )}
          </>
        )}
        {fieldError ? <Banner tone="error">{fieldError}</Banner> : null}
      </FormDrawer>
    </>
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
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
          gap: 3,
          alignItems: "start",
        }}
      >
        <Box component="form" onSubmit={save} noValidate>
          <FormGrid columns={2}>
            <FormItem>
              <TextField
                label="Nuevo nombre (opcional)"
                value={name}
                onChange={setName}
                maxLength={200}
                disabled={mutation.pending || jobId === ""}
              />
            </FormItem>
            <FormItem>
              <NumberField
                label="Nuevo puntaje (opcional)"
                value={score}
                onChange={setScore}
                min={0}
                max={1000}
                step="1"
                disabled={mutation.pending || jobId === ""}
              />
            </FormItem>
          </FormGrid>
          <SubmitButton pending={mutation.pending}>Guardar cambios</SubmitButton>
        </Box>
        <Box
          component="form"
          onSubmit={(event) => {
            event.preventDefault();
            void saveParent(event);
          }}
        >
          <SelectField
            label="Cargo superior"
            hint="Deje «Sin cargo superior» para dejar el cargo en la raíz."
            value={parent}
            onChange={setParent}
            options={[{ value: "", label: "Sin cargo superior" }, ...jobOptions(departments)]}
            disabled={mutation.pending || jobId === ""}
          />
          <Button
            className="button button-secondary"
            type="submit"
            disabled={mutation.pending || jobId === ""}
          >
            Guardar línea de reporte
          </Button>
        </Box>
      </Box>
    </WritePanel>
  );
}
