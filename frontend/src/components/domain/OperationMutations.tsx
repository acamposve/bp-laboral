import Box from "@mui/material/Box";
import { FieldError, Hint, Legend } from "../ui/Text";
import { Button } from "../ui/Button";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import Typography from "@mui/material/Typography";
import { useEffect, useState } from "react";

import {
  closePeriod,
  createBenefit,
  createPayrollEntry,
  createPerformanceEvaluation,
  createPeriod,
  deactivatePayrollEntry,
  finalizePerformanceEvaluation,
  ratePerformanceCompetency,
  ratePerformanceTask,
  reactivatePayrollEntry,
  setBenefitLevels,
  updateBenefit,
  updatePayrollEntry,
} from "../../api/commands";
import { getPayroll, getPerformanceDetail } from "../../api/domain";
import type {
  BenefitLevelRow,
  BenefitRow,
  PayrollRow,
  PerformanceDetail,
  PerformanceRow,
  PeriodRow,
} from "../../api/domain";
import { useMutation } from "../../hooks/useMutation";
import { AlertBanner } from "../ui/AlertBanner";
import { FormGrid, FormItem } from "../ui/FormGrid";
import { MutationFeedback, SubmitButton as SharedSubmitButton } from "../ui/MutationFeedback";
import { Banner } from "../Status";
import {
  CheckboxField,
  NumberField,
  SelectField,
  TextAreaField,
  TextField,
  parseIntInput,
  parseDecimalInput,
} from "../forms/Fields";
import { WritePanel } from "./Mutations";
import { PerformanceTaskEditor } from "./PerformanceTaskEditor";

import type { ReactNode } from "react";

const PERIOD_KINDS = [
  { value: "1", label: "Nómina" },
  { value: "2", label: "Beneficios" },
  { value: "3", label: "Evaluación" },
];

/** BEN-3: the closed frequency set; the off-set values are quarantined, never offered. */
const BENEFIT_FREQUENCIES = [
  { value: "1", label: "Anual" },
  { value: "2", label: "Semestral" },
  { value: "3", label: "Cuatrimestral" },
  { value: "4", label: "Trimestral" },
  { value: "6", label: "Bimestral" },
  { value: "12", label: "Mensual" },
  { value: "24", label: "Quincenal" },
  { value: "365", label: "Diario" },
];

/** The API returns the enum name; the form works with its closed numeric value. */
const BENEFIT_FREQUENCY_VALUES: Record<string, string> = {
  Annual: "1",
  Semiannual: "2",
  FourMonthly: "3",
  Quarterly: "4",
  Bimonthly: "6",
  Monthly: "12",
  TwiceMonthly: "24",
  Daily: "365",
};

const BENEFIT_KINDS = [
  { value: "1", label: "Fijo" },
  { value: "2", label: "Ocasional" },
];

const RATING_OPTIONS = [
  { value: "", label: "Sin valorar" },
  { value: "1", label: "1 · Muy bajo" },
  { value: "2", label: "2 · Bajo" },
  { value: "3", label: "3 · Medio" },
  { value: "4", label: "4 · Alto" },
  { value: "5", label: "5 · Muy alto" },
];

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return <MutationFeedback error={error} success={success} />;
}

function SubmitButton({
  pending,
  children,
  secondary,
  disabled,
}: {
  pending: boolean;
  children: ReactNode;
  secondary?: boolean;
  disabled?: boolean;
}) {
  return (
    <SharedSubmitButton pending={pending} secondary={secondary} disabled={disabled}>
      {children}
    </SharedSubmitButton>
  );
}

// ---------------------------------------------------------------- periods

export function PeriodPanel({
  periods,
  onChanged,
}: {
  periods: PeriodRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [kind, setKind] = useState("1");
  const [name, setName] = useState("");
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const [errors, setErrors] = useState<{ name?: string; start?: string; end?: string }>({});
  const [closing, setClosing] = useState("");

  const openPeriods = periods.filter((period) => period.status === "Open");

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors: { name?: string; start?: string; end?: string } = {};
    if (name.trim().length === 0) nextErrors.name = "El nombre del periodo es obligatorio.";
    if (startDate === "") nextErrors.start = "Indique la fecha inicial.";
    if (endDate === "") nextErrors.end = "Indique la fecha final.";
    if (startDate !== "" && endDate !== "" && endDate <= startDate)
      nextErrors.end = "La fecha final debe ser posterior a la inicial.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    const created = await mutation.run(
      () => createPeriod({ kind: Number(kind), name: name.trim(), startDate, endDate }),
      "Periodo creado.",
    );
    if (created) {
      setName("");
      setStartDate("");
      setEndDate("");
      onChanged();
    }
  }

  async function close() {
    const periodId = parseIntInput(closing);
    if (periodId === null) return;
    const result = await mutation.run(
      () => closePeriod(periodId),
      "Periodo cerrado; la nómina queda como instantánea.",
    );
    if (result) {
      setClosing("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Alta y cierre de periodos"
      description="Alta y cierre explícito de periodos (PER-1…PER-4). Los solapamientos y los nombres duplicados los rechaza el servidor."
      permission="Payroll.Manage"
      id="alta-cierre-periodos"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
          gap: 3,
          alignItems: "start",
        }}
      >
        <Box component="form" onSubmit={submit} noValidate>
          <FormGrid columns={2}>
            <FormItem span={2}>
              <SelectField
                label="Tipo de periodo"
                value={kind}
                onChange={setKind}
                options={PERIOD_KINDS}
                required
                disabled={mutation.pending}
              />
            </FormItem>
            <FormItem span={2}>
              <TextField
                label="Nombre del periodo"
                value={name}
                onChange={setName}
                required
                maxLength={200}
                error={errors.name}
                disabled={mutation.pending}
              />
            </FormItem>
            <FormItem>
              <TextField
                label="Fecha inicial"
                type="date"
                value={startDate}
                onChange={setStartDate}
                required
                error={errors.start}
                disabled={mutation.pending}
              />
            </FormItem>
            <FormItem>
              <TextField
                label="Fecha final"
                type="date"
                value={endDate}
                onChange={setEndDate}
                required
                error={errors.end}
                disabled={mutation.pending}
              />
            </FormItem>
          </FormGrid>
          <SubmitButton pending={mutation.pending}>Crear periodo</SubmitButton>
        </Box>
        <Box
          component="form"
          onSubmit={(event) => {
            event.preventDefault();
            void close();
          }}
        >
          <AlertBanner tone="warn">
            Cerrar es irreversible desde la API del SPA: la reapertura es administrativa (PER-2).
          </AlertBanner>
          <SelectField
            label="Cerrar periodo"
            value={closing}
            onChange={setClosing}
            options={[
              { value: "", label: "Seleccione un periodo abierto" },
              ...openPeriods.map((period) => ({ value: String(period.id), label: period.name })),
            ]}
            disabled={mutation.pending || openPeriods.length === 0}
          />
          <SubmitButton pending={mutation.pending} secondary disabled={closing === ""}>
            Cerrar periodo
          </SubmitButton>
        </Box>
      </Box>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- payroll

export function PayrollPanel({
  periods,
  jobOptions,
  entries,
  onChanged,
}: {
  periods: PeriodRow[];
  jobOptions: ReadonlyArray<{ value: string; label: string }>;
  entries: PayrollRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [periodId, setPeriodId] = useState("");
  const [editing, setEditing] = useState("");
  const [jobRoleId, setJobRoleId] = useState("");
  const [baseSalary, setBaseSalary] = useState("");
  const [monthlySalary, setMonthlySalary] = useState("");
  const [annualPackage, setAnnualPackage] = useState("");
  const [foreignCurrency, setForeignCurrency] = useState("0");
  const [tenureYears, setTenureYears] = useState("");
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const [inactivePeriodId, setInactivePeriodId] = useState("");
  const [inactiveEntries, setInactiveEntries] = useState<PayrollRow[]>([]);
  const [inactiveError, setInactiveError] = useState<string | null>(null);

  const payrollPeriods = periods.filter((period) => period.kind === "Payroll");

  /** Populating the form happens in the change handler, not in an effect: no cascading render. */
  function loadForEdit(entryId: string) {
    setEditing(entryId);
    const entry = entries.find((candidate) => String(candidate.id) === entryId);
    if (!entry) {
      setBaseSalary("");
      setMonthlySalary("");
      setAnnualPackage("");
      setForeignCurrency("0");
      setTenureYears("");
      return;
    }
    setBaseSalary(String(entry.baseSalary));
    setMonthlySalary(String(entry.monthlySalary));
    setAnnualPackage(String(entry.annualPackage));
    setForeignCurrency(String(entry.foreignCurrencyMonthly));
    setTenureYears(entry.tenureYears === null ? "" : String(entry.tenureYears));
  }

  async function deactivate() {
    const entryId = parseIntInput(editing);
    if (entryId === null) return;
    const result = await mutation.run(
      () => deactivatePayrollEntry(entryId),
      "Entrada desactivada; se conserva para conciliación y puede reactivarse.",
    );
    if (result) {
      setEditing("");
      setBaseSalary("");
      setMonthlySalary("");
      setAnnualPackage("");
      setForeignCurrency("0");
      setTenureYears("");
      onChanged();
    }
  }

  async function loadInactive() {
    const parsed = parseIntInput(inactivePeriodId);
    if (parsed === null) {
      setInactiveError("Seleccione un periodo para revisar.");
      return;
    }

    setInactiveError(null);
    try {
      const rows = await getPayroll(parsed, true);
      setInactiveEntries(rows.filter((row) => !row.isActive));
    } catch (cause) {
      setInactiveError(
        cause instanceof Error ? cause.message : "No se pudieron cargar las entradas inactivas.",
      );
    }
  }

  async function reactivate(entryId: number) {
    const result = await mutation.run(() => reactivatePayrollEntry(entryId), "Entrada reactivada.");
    if (result) {
      await loadInactive();
      onChanged();
    }
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors: Record<string, string | undefined> = {};
    const base = parseDecimalInput(baseSalary);
    const monthly = parseDecimalInput(monthlySalary);
    const annual = parseDecimalInput(annualPackage);
    const foreign = parseDecimalInput(foreignCurrency) ?? "0";
    const tenure = tenureYears.trim() === "" ? null : parseIntInput(tenureYears);

    if (base === null) nextErrors.baseSalary = "Indique el sueldo base mensual.";
    else if (monthly !== null && Number(base) > Number(monthly))
      nextErrors.baseSalary = "El sueldo base no puede superar el salario mensual (NOM-4).";
    if (monthly === null) nextErrors.monthlySalary = "Indique el salario mensual.";
    if (annual === null) nextErrors.annualPackage = "Indique el paquete anual.";
    if (tenureYears.trim() !== "" && tenure === null)
      nextErrors.tenureYears = "La antigüedad debe ser un número entero de años.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    if (editing !== "") {
      const entryId = parseIntInput(editing);
      if (entryId === null) return;
      const result = await mutation.run(
        () =>
          updatePayrollEntry(entryId, {
            baseSalary: base ?? undefined,
            monthlySalary: monthly ?? undefined,
            annualPackage: annual ?? undefined,
            foreignCurrencyMonthly: foreign,
            tenureYears: tenure,
          }),
        "Entrada de nómina actualizada; el factor lo recalculó el servidor.",
      );
      if (result) {
        setEditing("");
        onChanged();
      }
      return;
    }

    const parsedPeriodId = parseIntInput(periodId);
    const parsedJobRoleId = parseIntInput(jobRoleId);
    if (parsedPeriodId === null) {
      setErrors({ periodId: "Seleccione un periodo de nómina abierto." });
      return;
    }
    if (parsedJobRoleId === null) {
      setErrors({ jobRoleId: "Seleccione un cargo." });
      return;
    }

    const result = await mutation.run(
      () =>
        createPayrollEntry({
          periodId: parsedPeriodId,
          jobRoleId: parsedJobRoleId,
          baseSalary: base ?? undefined,
          monthlySalary: monthly ?? undefined,
          annualPackage: annual ?? undefined,
          foreignCurrencyMonthly: foreign,
          tenureYears: tenure,
        }),
      "Entrada de nómina creada; el factor lo derivó el servidor (NOM-1/NOM-2).",
    );
    if (result) {
      setBaseSalary("");
      setMonthlySalary("");
      setAnnualPackage("");
      setForeignCurrency("0");
      setTenureYears("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Gestión de entradas de nómina"
      description="El sueldo base, el salario mensual y el paquete anual se guardan por separado (NOM-4); el factor y su redondeo se calculan en el servidor y nunca se envían desde el cliente (NOM-1…NOM-4). Una entrada por cargo y periodo."
      permission="Payroll.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <Box component="form" onSubmit={submit} noValidate>
        <FormGrid columns={2}>
          <FormItem>
            <SelectField
              label="Periodo de nómina"
              value={periodId}
              onChange={setPeriodId}
              options={[
                { value: "", label: "Seleccione un periodo" },
                ...payrollPeriods.map((period) => ({ value: String(period.id), label: period.name })),
              ]}
              error={errors.periodId}
              disabled={mutation.pending || editing !== ""}
            />
          </FormItem>
          <FormItem>
            <SelectField
              label="Cargo"
              value={jobRoleId}
              onChange={setJobRoleId}
              options={[{ value: "", label: "Seleccione un cargo" }, ...jobOptions]}
              error={errors.jobRoleId}
              disabled={mutation.pending || editing !== ""}
            />
          </FormItem>
          <FormItem span={2}>
            <SelectField
              label="Entrada existente a editar"
              hint="Deje «Nueva entrada» para crear una entrada nueva en el periodo elegido."
              value={editing}
              onChange={loadForEdit}
              options={[
                { value: "", label: "Nueva entrada" },
                ...entries.map((entry) => ({
                  value: String(entry.id),
                  label: `${entry.jobName} · ${entry.periodName}`,
                })),
              ]}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Sueldo base mensual"
              hint="Porción del salario que sirve de base para los aumentos por mérito; no puede superar el salario mensual (NOM-4)."
              value={baseSalary}
              onChange={setBaseSalary}
              required
              error={errors.baseSalary}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Salario mensual"
              value={monthlySalary}
              onChange={setMonthlySalary}
              required
              error={errors.monthlySalary}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Paquete anual"
              hint="Debe ser mayor o igual al salario mensual (FRE-3)."
              value={annualPackage}
              onChange={setAnnualPackage}
              required
              error={errors.annualPackage}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Monto en moneda extranjera (mensual)"
              value={foreignCurrency}
              onChange={setForeignCurrency}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Antigüedad en años (opcional)"
              value={tenureYears}
              onChange={setTenureYears}
              min={0}
              max={100}
              step="1"
              error={errors.tenureYears}
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
        <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
          <SubmitButton pending={mutation.pending}>
            {editing === "" ? "Crear entrada de nómina" : "Guardar entrada de nómina"}
          </SubmitButton>
          {editing !== "" ? (
            <Button
              className="button button-secondary"
              type="button"
              disabled={mutation.pending}
              onClick={() => void deactivate()}
            >
              Desactivar entrada
            </Button>
          ) : null}
        </Box>
      </Box>

      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0, mb: 2 }}>
        <Legend>Entradas inactivas</Legend>
        <SelectField
          label="Periodo para revisar"
          value={inactivePeriodId}
          onChange={setInactivePeriodId}
          options={[
            { value: "", label: "Seleccione un periodo" },
            ...payrollPeriods.map((period) => ({
              value: String(period.id),
              label: period.name,
            })),
          ]}
          disabled={mutation.pending}
        />
        <Button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending}
          onClick={() => void loadInactive()}
        >
          Cargar inactivas
        </Button>
        {inactiveError ? <Banner tone="error">{inactiveError}</Banner> : null}
        {inactiveEntries.length > 0 ? (
          <TableContainer sx={{ mb: 2 }}>
            <Table size="small">
              <caption>Entradas desactivadas del periodo</caption>
              <TableHead>
                <TableRow>
                  <TableCell component="th" scope="col">
                    Cargo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Salario mensual
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Acción
                  </TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {inactiveEntries.map((entry) => (
                  <TableRow key={entry.id}>
                    <TableCell component="th" scope="row">
                      {entry.jobName}
                    </TableCell>
                    <TableCell>{String(entry.monthlySalary)}</TableCell>
                    <TableCell>
                      <Button
                        className="button button-secondary"
                        type="button"
                        disabled={mutation.pending}
                        onClick={() => void reactivate(Number(entry.id))}
                      >
                        Reactivar
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        ) : (
          <Hint>No hay entradas inactivas cargadas.</Hint>
        )}
      </Box>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- benefits

export function BenefitPanel({
  periods,
  benefits,
  levels,
  onChanged,
}: {
  periods: PeriodRow[];
  benefits: BenefitRow[];
  levels: BenefitLevelRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [periodId, setPeriodId] = useState("");
  const [editing, setEditing] = useState("");
  const [name, setName] = useState("");
  const [amount, setAmount] = useState("");
  const [headcount, setHeadcount] = useState("");
  const [frequency, setFrequency] = useState("12");
  const [kind, setKind] = useState("1");
  const [budget, setBudget] = useState("");
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const [assignmentBenefitId, setAssignmentBenefitId] = useState("");
  const [assignedLevelIds, setAssignedLevelIds] = useState<string[]>([]);
  const [assignmentError, setAssignmentError] = useState<string | null>(null);

  const activeLevels = levels.filter((level) => level.isActive);
  const benefitPeriods = periods.filter(
    (period) => period.kind === "Benefit" || period.kind === "Payroll",
  );

  function loadAssignment(benefitId: string) {
    setAssignmentBenefitId(benefitId);
    setAssignmentError(null);
    const benefit = benefits.find((candidate) => String(candidate.id) === benefitId);
    setAssignedLevelIds(
      (benefit?.levels ?? []).filter((level) => level.isActive).map((level) => String(level.id)),
    );
  }

  async function saveAssignment() {
    const benefitId = parseIntInput(assignmentBenefitId);
    if (benefitId === null) {
      setAssignmentError("Seleccione un beneficio.");
      return;
    }

    setAssignmentError(null);
    const result = await mutation.run(
      () => setBenefitLevels(benefitId, { levelIds: assignedLevelIds.map(Number) }),
      "Niveles del beneficio actualizados.",
    );
    if (result) onChanged();
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors: Record<string, string | undefined> = {};
    if (name.trim().length === 0) nextErrors.name = "El nombre del beneficio es obligatorio.";
    const parsedAmount = parseDecimalInput(amount);
    const parsedBudget = parseDecimalInput(budget);
    const parsedHeadcount = parseIntInput(headcount);
    if (parsedAmount === null) nextErrors.amount = "Indique el monto por persona.";
    if (parsedBudget === null) nextErrors.budget = "Indique el presupuesto.";
    if (parsedHeadcount === null) nextErrors.headcount = "Indique el número de personas.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    const payload = {
      name: name.trim(),
      amount: parsedAmount ?? undefined,
      headcount: parsedHeadcount ?? undefined,
      frequency: Number(frequency),
      kind: Number(kind),
      budget: parsedBudget ?? undefined,
    };

    if (editing !== "") {
      const benefitId = parseIntInput(editing);
      if (benefitId === null) return;
      const result = await mutation.run(
        () => updateBenefit(benefitId, payload),
        "Beneficio actualizado; total y diferencia se derivaron en el servidor.",
      );
      if (result) {
        setEditing("");
        setName("");
        setAmount("");
        setHeadcount("");
        setBudget("");
        onChanged();
      }
      return;
    }

    const parsedPeriodId = parseIntInput(periodId);
    if (parsedPeriodId === null) {
      setErrors({ periodId: "Seleccione un periodo." });
      return;
    }

    const result = await mutation.run(
      () => createBenefit({ ...payload, periodId: parsedPeriodId }),
      "Beneficio creado; total y diferencia se derivaron en el servidor (BEN-1).",
    );
    if (result) {
      setName("");
      setAmount("");
      setHeadcount("");
      setBudget("");
      onChanged();
    }
  }

  function loadForEdit(benefitId: string) {
    setEditing(benefitId);
    const benefit = benefits.find((candidate) => String(candidate.id) === benefitId);
    if (!benefit) {
      setName("");
      setAmount("");
      setHeadcount("");
      setBudget("");
      return;
    }
    setName(benefit.name);
    setAmount(String(benefit.amount));
    setHeadcount(String(benefit.headcount));
    setFrequency(BENEFIT_FREQUENCY_VALUES[benefit.frequency] ?? "12");
    setKind(benefit.kind === "Occasional" ? "2" : "1");
    setBudget(String(benefit.budget));
  }

  return (
    <WritePanel
      title="Gestión de beneficios"
      description="El total anual (monto × personas × frecuencia) y la diferencia con el presupuesto se derivan en el servidor y nunca se persisten (BEN-1…BEN-6)."
      permission="Benefits.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <SelectField
        label="Beneficio existente a editar"
        hint="Deje «Nuevo beneficio» para crear uno nuevo."
        value={editing}
        onChange={loadForEdit}
        options={[
          { value: "", label: "Nuevo beneficio" },
          ...benefits.map((benefit) => ({
            value: String(benefit.id),
            label: `${benefit.name} · ${benefit.periodName}`,
          })),
        ]}
        disabled={mutation.pending}
      />
      <Box component="form" onSubmit={submit} noValidate>
        <FormGrid columns={2}>
          <FormItem>
            <SelectField
              label="Periodo"
              value={periodId}
              onChange={setPeriodId}
              options={[
                { value: "", label: "Seleccione un periodo" },
                ...benefitPeriods.map((period) => ({ value: String(period.id), label: period.name })),
              ]}
              error={errors.periodId}
              disabled={mutation.pending || editing !== ""}
            />
          </FormItem>
          <FormItem>
            <TextField
              label="Nombre del beneficio"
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
              label="Monto por persona"
              value={amount}
              onChange={setAmount}
              required
              error={errors.amount}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Personas"
              value={headcount}
              onChange={setHeadcount}
              required
              min={0}
              step="1"
              error={errors.headcount}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <SelectField
              label="Frecuencia (veces al año)"
              value={frequency}
              onChange={setFrequency}
              options={BENEFIT_FREQUENCIES}
              required
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <SelectField
              label="Tipo"
              value={kind}
              onChange={setKind}
              options={BENEFIT_KINDS}
              required
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Presupuesto"
              value={budget}
              onChange={setBudget}
              required
              error={errors.budget}
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
        <SubmitButton pending={mutation.pending}>
          {editing === "" ? "Crear beneficio" : "Guardar beneficio"}
        </SubmitButton>
      </Box>

      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0, mb: 2 }}>
        <Legend>Asignación por nivel</Legend>
        <Hint>
          Solo se asignan niveles activos; guardar reemplaza el conjunto del beneficio y el periodo
          debe estar abierto (T4-04).
        </Hint>
        <SelectField
          label="Beneficio para asignar niveles"
          value={assignmentBenefitId}
          onChange={loadAssignment}
          options={[
            { value: "", label: "Seleccione un beneficio" },
            ...benefits.map((benefit) => ({
              value: String(benefit.id),
              label: `${benefit.name} · ${benefit.periodName}`,
            })),
          ]}
          disabled={mutation.pending}
        />
        {assignmentError ? <FieldError role="alert">{assignmentError}</FieldError> : null}
        {activeLevels.length === 0 ? (
          <Hint>Cree niveles organizativos activos para asignarlos a un beneficio.</Hint>
        ) : (
          <Box sx={{ mt: 1 }}>
            {activeLevels.map((level) => (
              <CheckboxField
                key={level.id}
                label={level.name}
                checked={assignedLevelIds.includes(String(level.id))}
                disabled={mutation.pending || assignmentBenefitId === ""}
                onChange={(checked) =>
                  setAssignedLevelIds((current) =>
                    checked
                      ? [...current, String(level.id)]
                      : current.filter((id) => id !== String(level.id)),
                  )
                }
              />
            ))}
          </Box>
        )}
        <Button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending || assignmentBenefitId === ""}
          onClick={() => void saveAssignment()}
        >
          Guardar niveles
        </Button>
      </Box>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- performance

type ObjectiveDraft = { name: string; weight: string; tasks: string };
type CompetencyDraft = { name: string; weight: string };

export function PerformancePanel({
  evaluations,
  payrollEntries,
  periods,
  onChanged,
}: {
  evaluations: PerformanceRow[];
  payrollEntries: PayrollRow[];
  periods: PeriodRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();

  const [periodId, setPeriodId] = useState("");
  const [payrollEntryId, setPayrollEntryId] = useState("");
  const [objectives, setObjectives] = useState<ObjectiveDraft[]>([
    { name: "", weight: "200", tasks: "" },
  ]);
  const [competencies, setCompetencies] = useState<CompetencyDraft[]>([
    { name: "", weight: "200" },
  ]);
  const [createErrors, setCreateErrors] = useState<Record<string, string | undefined>>({});

  const [selected, setSelected] = useState("");
  const [detail, setDetail] = useState<PerformanceDetail | null>(null);
  const [detailError, setDetailError] = useState<string | null>(null);
  const [ratings, setRatings] = useState<Record<string, string>>({});
  const [ratingMutation, setRatingMutation] = useState(false);
  const [ratingError, setRatingError] = useState<string | null>(null);
  const [ratingSuccess, setRatingSuccess] = useState<string | null>(null);

  const evaluationPeriods = periods.filter((period) => period.kind === "Evaluation");

  /** Resets the rating form in the change handler so the effect only performs the fetch. */
  function selectEvaluation(evaluationId: string) {
    setSelected(evaluationId);
    setDetail(null);
    setDetailError(null);
    setRatingError(null);
    setRatingSuccess(null);
    setRatings({});
  }

  useEffect(() => {
    if (selected === "") return;
    let active = true;
    getPerformanceDetail(Number(selected))
      .then((value) => {
        if (!active) return;
        setDetail(value);
        const next: Record<string, string> = {};
        value?.objectives.forEach((objective) =>
          objective.tasks.forEach((task) => {
            next[`task-${task.id}`] = task.quality === null ? "" : String(task.quality);
          }),
        );
        value?.competencies.forEach((competency) => {
          next[`competency-${competency.id}`] =
            competency.rango === null ? "" : String(competency.rango);
        });
        setRatings(next);
      })
      .catch((cause: unknown) => {
        if (active)
          setDetailError(
            cause instanceof Error ? cause.message : "No se pudo cargar la evaluación.",
          );
      });
    return () => {
      active = false;
    };
  }, [selected]);

  async function submitCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextErrors: Record<string, string | undefined> = {};
    const parsedPeriodId = parseIntInput(periodId);
    const parsedPayrollId = parseIntInput(payrollEntryId);
    if (parsedPeriodId === null) nextErrors.periodId = "Seleccione un periodo de evaluación.";
    if (parsedPayrollId === null) nextErrors.payrollEntryId = "Seleccione una entrada de nómina.";

    const objectivePayload = objectives
      .filter((objective) => objective.name.trim().length > 0)
      .map((objective) => ({
        name: objective.name.trim(),
        weight: parseIntInput(objective.weight) ?? 0,
        taskDescriptions: objective.tasks
          .split("\n")
          .map((line) => line.trim())
          .filter((line) => line.length > 0),
      }));
    const competencyPayload = competencies
      .filter((competency) => competency.name.trim().length > 0)
      .map((competency) => ({
        name: competency.name.trim(),
        weight: parseIntInput(competency.weight) ?? 0,
      }));

    if (objectivePayload.length === 0)
      nextErrors.objectives = "Añada al menos un objetivo con nombre.";
    if (competencyPayload.length === 0)
      nextErrors.competencies = "Añada al menos una competencia con nombre.";
    setCreateErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0 || parsedPeriodId === null || parsedPayrollId === null)
      return;

    const result = await mutation.run(
      () =>
        createPerformanceEvaluation({
          periodId: parsedPeriodId,
          payrollEntryId: parsedPayrollId,
          objectives: objectivePayload,
          competencies: competencyPayload,
        }),
      "Evaluación creada en borrador. Valore las tareas y competencias antes de finalizar.",
    );
    if (result) {
      setObjectives([{ name: "", weight: "200", tasks: "" }]);
      setCompetencies([{ name: "", weight: "200" }]);
      onChanged();
    }
  }

  async function saveRatings() {
    if (!detail) return;
    setRatingMutation(true);
    setRatingError(null);
    setRatingSuccess(null);
    try {
      for (const objective of detail.objectives) {
        for (const task of objective.tasks) {
          const raw = ratings[`task-${task.id}`] ?? "";
          const quality = parseIntInput(raw);
          if (quality === null) continue;
          if (task.quality === quality) continue;
          await ratePerformanceTask(Number(detail.id), Number(task.id), quality);
        }
      }
      for (const competency of detail.competencies) {
        const raw = ratings[`competency-${competency.id}`] ?? "";
        const rango = parseIntInput(raw);
        if (rango === null) continue;
        if (competency.rango === rango) continue;
        await ratePerformanceCompetency(Number(detail.id), Number(competency.id), rango);
      }
      setRatingSuccess("Valoraciones guardadas.");
      const refreshed = await getPerformanceDetail(Number(detail.id));
      setDetail(refreshed);
      onChanged();
    } catch (cause) {
      setRatingError(
        cause instanceof Error ? cause.message : "No se pudieron guardar las valoraciones.",
      );
    } finally {
      setRatingMutation(false);
    }
  }

  async function refreshDetail() {
    if (selected === "") return;
    setDetail(await getPerformanceDetail(Number(selected)));
    onChanged();
  }

  async function finalize() {
    if (!detail) return;
    setRatingMutation(true);
    setRatingError(null);
    setRatingSuccess(null);
    try {
      await finalizePerformanceEvaluation(Number(detail.id));
      setRatingSuccess(
        "Evaluación finalizada y bloqueada; el servidor recalculó los puntajes (DES-1/DES-2).",
      );
      setDetail(await getPerformanceDetail(Number(detail.id)));
      onChanged();
    } catch (cause) {
      setRatingError(
        cause instanceof Error ? cause.message : "No se pudo finalizar la evaluación.",
      );
    } finally {
      setRatingMutation(false);
    }
  }

  return (
    <WritePanel
      title="Gestión de evaluaciones de desempeño"
      description="Objetivos y competencias se valoran y se informan por separado, sin total combinado (DES-5 opción A). Los pesos deben sumar 200 y el puntaje se calcula en el servidor."
      permission="Performance.Manage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <Box component="form" onSubmit={submitCreate} noValidate>
        <FormGrid columns={2}>
          <FormItem>
            <SelectField
              label="Periodo de evaluación"
              value={periodId}
              onChange={setPeriodId}
              options={[
                { value: "", label: "Seleccione un periodo" },
                ...evaluationPeriods.map((period) => ({
                  value: String(period.id),
                  label: period.name,
                })),
              ]}
              error={createErrors.periodId}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <SelectField
              label="Entrada de nómina evaluada"
              value={payrollEntryId}
              onChange={setPayrollEntryId}
              options={[
                { value: "", label: "Seleccione una entrada" },
                ...payrollEntries.map((entry) => ({
                  value: String(entry.id),
                  label: `${entry.jobName} · ${entry.periodName}`,
                })),
              ]}
              error={createErrors.payrollEntryId}
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
        <Box component="fieldset" sx={{ border: 0, p: 0, m: 0, mb: 2 }}>
          <Legend>Objetivos</Legend>
          {createErrors.objectives ? (
            <FieldError role="alert">{createErrors.objectives}</FieldError>
          ) : null}
          {objectives.map((objective, index) => (
            <Box key={index} sx={{ mb: 2 }}>
              <TextField
                label={`Objetivo ${index + 1}`}
                value={objective.name}
                onChange={(value) =>
                  setObjectives((current) =>
                    current.map((item, position) =>
                      position === index ? { ...item, name: value } : item,
                    ),
                  )
                }
                maxLength={200}
                disabled={mutation.pending}
              />
              <NumberField
                label={`Peso del objetivo ${index + 1}`}
                value={objective.weight}
                onChange={(value) =>
                  setObjectives((current) =>
                    current.map((item, position) =>
                      position === index ? { ...item, weight: value } : item,
                    ),
                  )
                }
                min={0}
                max={200}
                step="1"
                disabled={mutation.pending}
              />
              <TextAreaField
                label={`Tareas del objetivo ${index + 1}`}
                hint="Una tarea por línea."
                rows={3}
                value={objective.tasks}
                disabled={mutation.pending}
                onChange={(value) =>
                  setObjectives((current) =>
                    current.map((item, position) =>
                      position === index ? { ...item, tasks: value } : item,
                    ),
                  )
                }
              />
              <Button
                className="button button-secondary"
                type="button"
                disabled={mutation.pending || objectives.length === 1}
                onClick={() =>
                  setObjectives((current) => current.filter((_, position) => position !== index))
                }
              >
                Quitar objetivo {index + 1}
              </Button>
            </Box>
          ))}
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending}
            onClick={() =>
              setObjectives((current) => [...current, { name: "", weight: "0", tasks: "" }])
            }
          >
            Añadir objetivo
          </Button>
        </Box>
        <Box component="fieldset" sx={{ border: 0, p: 0, m: 0, mb: 2 }}>
          <Legend>Competencias</Legend>
          {createErrors.competencies ? (
            <FieldError role="alert">{createErrors.competencies}</FieldError>
          ) : null}
          {competencies.map((competency, index) => (
            <Box key={index} sx={{ mb: 2 }}>
              <TextField
                label={`Competencia ${index + 1}`}
                value={competency.name}
                onChange={(value) =>
                  setCompetencies((current) =>
                    current.map((item, position) =>
                      position === index ? { ...item, name: value } : item,
                    ),
                  )
                }
                maxLength={200}
                disabled={mutation.pending}
              />
              <NumberField
                label={`Peso de la competencia ${index + 1}`}
                value={competency.weight}
                onChange={(value) =>
                  setCompetencies((current) =>
                    current.map((item, position) =>
                      position === index ? { ...item, weight: value } : item,
                    ),
                  )
                }
                min={0}
                max={200}
                step="1"
                disabled={mutation.pending}
              />
              <Button
                className="button button-secondary"
                type="button"
                disabled={mutation.pending || competencies.length === 1}
                onClick={() =>
                  setCompetencies((current) => current.filter((_, position) => position !== index))
                }
              >
                Quitar competencia {index + 1}
              </Button>
            </Box>
          ))}
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending}
            onClick={() => setCompetencies((current) => [...current, { name: "", weight: "0" }])}
          >
            Añadir competencia
          </Button>
        </Box>
        <SubmitButton pending={mutation.pending}>Crear evaluación</SubmitButton>
      </Box>

      <Typography variant="h6" component="h3" sx={{ mt: 3, mb: 1.5 }}>
        Valorar y finalizar
      </Typography>
      <SelectField
        label="Evaluación"
        value={selected}
        onChange={selectEvaluation}
        options={[
          { value: "", label: "Seleccione una evaluación" },
          ...evaluations.map((evaluation) => ({
            value: String(evaluation.id),
            label: `${evaluation.periodName} · ${evaluation.status}`,
          })),
        ]}
        disabled={ratingMutation}
      />
      {detailError ? <Banner tone="error">{detailError}</Banner> : null}
      {ratingError ? <Banner tone="error">{ratingError}</Banner> : null}
      {ratingSuccess ? <Banner tone="info">{ratingSuccess}</Banner> : null}
      {detail ? (
        <>
          <Hint>
            Estado: {detail.status === "Finalized" ? "finalizada y bloqueada" : "en borrador"} ·
            categoría: {detail.categoryLabel ?? "n/d"}
          </Hint>
          {detail.objectives.map((objective) => (
            <Box key={objective.id} sx={{ mb: 2 }}>
              <Typography variant="subtitle2" component="p" sx={{ fontWeight: 600, mb: 1 }}>
                Objetivo: {objective.name} (peso {objective.weight})
              </Typography>
              <TableContainer sx={{ mb: 2 }}>
                <Table size="small">
                  <caption>Tareas del objetivo {objective.name}</caption>
                  <TableHead>
                    <TableRow>
                      <TableCell component="th" scope="col">
                        Tarea
                      </TableCell>
                      <TableCell component="th" scope="col">
                        Calidad
                      </TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {objective.tasks.map((task, index) => (
                      <TableRow key={task.id}>
                        <TableCell component="th" scope="row">
                          {task.description}
                        </TableCell>
                        <TableCell>
                          <SelectField
                            label={`Calidad de ${task.description}`}
                            value={ratings[`task-${task.id}`] ?? ""}
                            onChange={(value) =>
                              setRatings((current) => ({ ...current, [`task-${task.id}`]: value }))
                            }
                            options={RATING_OPTIONS}
                            disabled={ratingMutation || detail.status === "Finalized"}
                          />
                          <Hint component="span">{`Tarea ${index + 1}`}</Hint>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            </Box>
          ))}
          {detail.competencies.map((competency) => (
            <SelectField
              key={competency.id}
              label={`Competencia: ${competency.name} (peso ${competency.weight})`}
              value={ratings[`competency-${competency.id}`] ?? ""}
              onChange={(value) =>
                setRatings((current) => ({ ...current, [`competency-${competency.id}`]: value }))
              }
              options={RATING_OPTIONS}
              disabled={ratingMutation || detail.status === "Finalized"}
            />
          ))}
          <Button
            className="button"
            type="button"
            disabled={ratingMutation || detail.status === "Finalized"}
            onClick={() => void saveRatings()}
          >
            {ratingMutation ? "Guardando…" : "Guardar valoraciones"}
          </Button>{" "}
          <Button
            className="button button-secondary"
            type="button"
            disabled={ratingMutation || detail.status === "Finalized"}
            onClick={() => void finalize()}
          >
            Finalizar evaluación
          </Button>
          <PerformanceTaskEditor
            detail={detail}
            locked={detail.status === "Finalized"}
            onRefreshed={refreshDetail}
          />
        </>
      ) : null}
    </WritePanel>
  );
}
