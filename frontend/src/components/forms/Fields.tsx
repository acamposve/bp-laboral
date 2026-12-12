import { useId } from "react";

import type { ReactNode } from "react";

type BaseFieldProps = {
  label: string;
  hint?: string;
  error?: string;
  required?: boolean;
  disabled?: boolean;
};

function describedBy(id: string, hint?: string, error?: string): string | undefined {
  const ids = [hint ? `${id}-hint` : null, error ? `${id}-error` : null].filter(Boolean);
  return ids.length > 0 ? ids.join(" ") : undefined;
}

/**
 * Accessible field scaffold (WCAG 2.2 AA §6): an explicit `<label for>`, a hint and an error
 * message both referenced through `aria-describedby`, and `aria-invalid` on the control. The
 * visible error also carries `role="alert"` so it is announced without moving focus.
 */
function FieldShell({
  id,
  label,
  hint,
  error,
  required,
  children,
}: BaseFieldProps & { id: string; children: ReactNode }) {
  return (
    <div className="field">
      <label className="field-label" htmlFor={id}>
        {label}
        {required ? <span aria-hidden="true"> *</span> : null}
      </label>
      {hint ? (
        <p className="field-hint" id={`${id}-hint`}>
          {hint}
        </p>
      ) : null}
      {children}
      {error ? (
        <p className="field-error" id={`${id}-error`} role="alert">
          {error}
        </p>
      ) : null}
    </div>
  );
}

export function TextField({
  label,
  value,
  onChange,
  hint,
  error,
  required,
  disabled,
  type = "text",
  maxLength,
  autoComplete,
}: BaseFieldProps & {
  value: string;
  onChange: (value: string) => void;
  type?: "text" | "date" | "email";
  maxLength?: number;
  autoComplete?: string;
}) {
  const id = useId();
  return (
    <FieldShell id={id} label={label} hint={hint} error={error} required={required}>
      <input
        id={id}
        className="text-input"
        type={type}
        value={value}
        maxLength={maxLength}
        autoComplete={autoComplete}
        required={required}
        aria-required={required}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        onChange={(event) => onChange(event.target.value)}
      />
    </FieldShell>
  );
}

/**
 * Password control with the same accessibility contract as {@link TextField}. The value is never
 * prefilled, echoed or persisted; `autoComplete` distinguishes the current credential from a new
 * one so password managers behave.
 */
export function PasswordField({
  label,
  value,
  onChange,
  hint,
  error,
  required,
  disabled,
  autoComplete = "new-password",
}: BaseFieldProps & {
  value: string;
  onChange: (value: string) => void;
  autoComplete?: "current-password" | "new-password";
}) {
  const id = useId();
  return (
    <FieldShell id={id} label={label} hint={hint} error={error} required={required}>
      <input
        id={id}
        className="text-input"
        type="password"
        value={value}
        autoComplete={autoComplete}
        required={required}
        aria-required={required}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        onChange={(event) => onChange(event.target.value)}
      />
    </FieldShell>
  );
}

export function NumberField({
  label,
  value,
  onChange,
  hint,
  error,
  required,
  disabled,
  min,
  max,
  step,
}: BaseFieldProps & {
  value: string;
  onChange: (value: string) => void;
  min?: number;
  max?: number;
  step?: string;
}) {
  const id = useId();
  return (
    <FieldShell id={id} label={label} hint={hint} error={error} required={required}>
      <input
        id={id}
        className="text-input"
        type="number"
        inputMode="decimal"
        value={value}
        min={min}
        max={max}
        step={step ?? "any"}
        required={required}
        aria-required={required}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        onChange={(event) => onChange(event.target.value)}
      />
    </FieldShell>
  );
}

export function SelectField({
  label,
  value,
  onChange,
  options,
  hint,
  error,
  required,
  disabled,
}: BaseFieldProps & {
  value: string;
  onChange: (value: string) => void;
  options: ReadonlyArray<{ value: string; label: string }>;
}) {
  const id = useId();
  return (
    <FieldShell id={id} label={label} hint={hint} error={error} required={required}>
      <select
        id={id}
        className="text-input"
        value={value}
        required={required}
        aria-required={required}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        onChange={(event) => onChange(event.target.value)}
      >
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </FieldShell>
  );
}

/**
 * Parse a numeric form value without ever using `Number` for money: the decimal string is sent
 * to the server unchanged, where money is a decimal (A-004: money never becomes a JS number
 * for calculation).
 */
export function parseDecimalInput(value: string): string | null {
  const trimmed = value.trim();
  if (trimmed === "") return null;
  return /^-?\d+(?:[.,]\d+)?$/.test(trimmed) ? trimmed.replace(",", ".") : null;
}

export function parseIntInput(value: string): number | null {
  const trimmed = value.trim();
  if (trimmed === "") return null;
  return /^-?\d+$/.test(trimmed) ? Number.parseInt(trimmed, 10) : null;
}
