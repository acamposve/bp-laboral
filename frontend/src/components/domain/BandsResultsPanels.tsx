import { FieldError } from "../ui/Text";
import { Button } from "../ui/Button";
import { useState } from "react";

import { saveResultInputs, saveSalaryBandParameters } from "../../api/commands";
import type { CompensationResult, SalaryBand } from "../../api/domain";
import { useMutation } from "../../hooks/useMutation";
import { FormGrid, FormItem } from "../ui/FormGrid";
import { FormDrawer } from "../ui/FormDrawer";
import { NumberField, parseDecimalInput } from "../forms/Fields";

import { WritePanel } from "./Mutations";

/**
 * F5 write surfaces for the two screens that still had a Razor form after F4. Both commands answer
 * with the same projection as their `GET`, so the panel hands the server response back to the page
 * and never recomputes a band, a difference or a ratio in the browser.
 *
 * The six band rates travel as fractions — exactly the unit `GET /api/v1/salary-bands/{category}`
 * returns — while the form displays percentages, which is how the tenant configures them. That
 * percentage is a display unit only: it is moved with {@link shiftDecimalPoint} on the digit string
 * so no floating-point multiplication ever touches a configured rate.
 */

type RateKey = "growthRate" | "progressionRate" | "annualGrowthRate" | "annualProgressionRate";
type AmountKey = "minimumSalary" | "annualMinimumSalary";

const RATE_FIELDS: ReadonlyArray<{ key: RateKey; label: string }> = [
  { key: "growthRate", label: "Crecimiento entre grados, mensual" },
  { key: "progressionRate", label: "Progresión del rango, mensual" },
  { key: "annualGrowthRate", label: "Crecimiento entre grados, anual" },
  { key: "annualProgressionRate", label: "Progresión del rango, anual" },
];

/**
 * Moves the decimal point of a decimal string by `places` positions (positive multiplies,
 * negative divides). String arithmetic keeps the exact configured value: `0.9` becomes `90`, never
 * `90.00000000000001`.
 */
export function shiftDecimalPoint(value: string, places: number): string {
  const trimmed = value.trim();
  if (!/^-?\d+(?:[.,]\d+)?$/.test(trimmed)) return "";
  const negative = trimmed.startsWith("-");
  const unsigned = (negative ? trimmed.slice(1) : trimmed).replace(",", ".");
  const [integerPart, fractionPart = ""] = unsigned.split(".");
  const digits = integerPart + fractionPart;
  const pointIndex = integerPart.length + places;

  let shifted: string;
  if (pointIndex <= 0) {
    shifted = `0.${"0".repeat(-pointIndex)}${digits}`;
  } else if (pointIndex >= digits.length) {
    shifted = `${digits}${"0".repeat(pointIndex - digits.length)}`;
  } else {
    shifted = `${digits.slice(0, pointIndex)}.${digits.slice(pointIndex)}`;
  }

  shifted = shifted.includes(".") ? shifted.replace(/0+$/, "").replace(/\.$/, "") : shifted;
  shifted = shifted.replace(/^0+(?=\d)/, "");
  return `${negative ? "-" : ""}${shifted}`;
}

/** Fraction from the API → percentage shown in the input. */
export function fractionToPercentInput(value: string | number): string {
  return shiftDecimalPoint(String(value), 2);
}

/** Percentage typed by the user → fraction sent to the command; `null` when not a decimal. */
export function percentInputToFraction(value: string): string | null {
  const shifted = shiftDecimalPoint(value, -2);
  return shifted === "" ? null : shifted;
}

export function SalaryBandParametersPanel({
  band,
  onSaved,
}: {
  band: SalaryBand;
  onSaved: (updated: SalaryBand) => void;
}) {
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [amounts, setAmounts] = useState<Record<AmountKey, string>>({
    minimumSalary: String(band.minimumSalary),
    annualMinimumSalary: String(band.annualMinimumSalary),
  });
  const [rates, setRates] = useState<Record<RateKey, string>>({
    growthRate: fractionToPercentInput(band.growthRate),
    progressionRate: fractionToPercentInput(band.progressionRate),
    annualGrowthRate: fractionToPercentInput(band.annualGrowthRate),
    annualProgressionRate: fractionToPercentInput(band.annualProgressionRate),
  });
  const [fieldError, setFieldError] = useState<string | null>(null);

  const isWorkshop = band.category === "Workshop";

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const minimumSalary = parseDecimalInput(amounts.minimumSalary);
    const annualMinimumSalary = parseDecimalInput(amounts.annualMinimumSalary);
    const growthRate = percentInputToFraction(rates.growthRate);
    const progressionRate = percentInputToFraction(rates.progressionRate);
    const annualGrowthRate = percentInputToFraction(rates.annualGrowthRate);
    const annualProgressionRate = percentInputToFraction(rates.annualProgressionRate);

    if (minimumSalary === null || annualMinimumSalary === null) {
      setFieldError("El mínimo mensual y el mínimo anual deben ser importes válidos.");
      return;
    }
    if (
      growthRate === null ||
      progressionRate === null ||
      annualGrowthRate === null ||
      annualProgressionRate === null
    ) {
      setFieldError("Los cuatro porcentajes deben ser valores numéricos.");
      return;
    }

    setFieldError(null);
    const saved = await mutation.run(
      () =>
        saveSalaryBandParameters(isWorkshop ? 2 : 1, {
          minimumSalary,
          growthRate,
          progressionRate,
          annualMinimumSalary,
          annualGrowthRate,
          annualProgressionRate,
        }),
      "Parámetros de bandas guardados.",
    );
    if (saved) onSaved(saved);
  }

  return (
    <>
      <WritePanel
        title={`Parámetros de bandas · ${isWorkshop ? "taller" : "administrativa"}`}
        description="BAN-4…BAN-7: los parámetros se guardan por categoría y el servidor recalcula todas las bandas. Los porcentajes se convierten a su tasa equivalente y el resultado se vuelve a leer del servidor."
        permission="SalaryBands.Manage"
      >
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          Editar parámetros
        </Button>
      </WritePanel>
      <FormDrawer
        open={open}
        title={`Parámetros de bandas · ${isWorkshop ? "taller" : "administrativa"}`}
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Guardar parámetros"
        error={mutation.error}
        success={mutation.success}
      >
        <FormGrid columns={2}>
          <FormItem>
            <NumberField
              label="Salario mínimo mensual"
              value={amounts.minimumSalary}
              onChange={(value) => setAmounts((current) => ({ ...current, minimumSalary: value }))}
              required
              min={0}
              hint="Mínimo del primer grado de la escala de la categoría."
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Salario mínimo anual"
              value={amounts.annualMinimumSalary}
              onChange={(value) =>
                setAmounts((current) => ({ ...current, annualMinimumSalary: value }))
              }
              required
              min={0}
              hint="BAN-6: los parámetros anuales son independientes de los mensuales."
            />
          </FormItem>
          {RATE_FIELDS.map((field) => (
            <FormItem key={field.key}>
              <NumberField
                label={`${field.label} (%)`}
                value={rates[field.key]}
                onChange={(value) => setRates((current) => ({ ...current, [field.key]: value }))}
                required
                min={0}
              />
            </FormItem>
          ))}
        </FormGrid>
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}

export function ResultInputsPanel({
  periodId,
  result,
  onSaved,
}: {
  periodId: number;
  result: CompensationResult;
  onSaved: (updated: CompensationResult) => void;
}) {
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [sales, setSales] = useState(result.sales === null ? "" : String(result.sales));
  const [budget, setBudget] = useState(result.budget === null ? "" : String(result.budget));
  const [fieldError, setFieldError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const salesValue = parseDecimalInput(sales);
    const budgetValue = parseDecimalInput(budget);
    if (salesValue === null || budgetValue === null) {
      setFieldError("Las ventas y el presupuesto deben ser importes válidos.");
      return;
    }

    setFieldError(null);
    const saved = await mutation.run(
      () => saveResultInputs(periodId, { sales: salesValue, budget: budgetValue }),
      "Ventas y presupuesto guardados.",
    );
    if (saved) onSaved(saved);
  }

  return (
    <>
      <WritePanel
        title="Ventas y presupuesto del periodo"
        description="RES-5/RES-7: sólo se configuran las ventas y el presupuesto. Las diferencias, el compa-ratio y los rangos los calcula el servidor y vuelven en la misma vista de resultados."
        permission="Results.Manage"
      >
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          Editar ventas y presupuesto
        </Button>
      </WritePanel>
      <FormDrawer
        open={open}
        title="Ventas y presupuesto del periodo"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Guardar ventas y presupuesto"
        error={mutation.error}
        success={mutation.success}
      >
        <FormGrid columns={2}>
          <FormItem>
            <NumberField
              label="Ventas del periodo"
              value={sales}
              onChange={setSales}
              required
              min={0}
              hint="Un periodo sin ventas se informa como n/d en los resultados (RES-7)."
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Presupuesto de nómina"
              value={budget}
              onChange={setBudget}
              required
              min={0}
            />
          </FormItem>
        </FormGrid>
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}
