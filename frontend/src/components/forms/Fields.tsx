import { useId } from "react";

import Checkbox from "@mui/material/Checkbox";
import FormControlLabel from "@mui/material/FormControlLabel";
import MuiTextField from "@mui/material/TextField";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

type BaseFieldProps = {
  id?: string;
  name?: string;
  label: string;
  hint?: string;
  error?: string;
  required?: boolean;
  disabled?: boolean;
};

type SlotProps = {
  htmlInput?: Record<string, unknown>;
  inputLabel?: Record<string, unknown>;
  formHelperText?: { role?: "alert" };
  select?: Record<string, unknown>;
};

/**
 * Shared MUI TextField contract. The hint/error are rendered by MUI's helper text; when the field
 * is invalid the helper text gets `role="alert"` so the error is announced without moving focus.
 * `required` is applied to the native control without MUI's visual asterisk, which keeps the label
 * text and its accessible name exactly as the existing screens and tests expect.
 */
function useCommonProps({
  id: explicitId,
  name,
  label,
  hint,
  error,
  required,
  disabled,
}: BaseFieldProps): {
  textFieldProps: Record<string, unknown>;
  slotProps: SlotProps;
} {
  const generatedId = useId();
  const id = explicitId ?? generatedId;
  return {
    textFieldProps: {
      id,
      name,
      label,
      fullWidth: true,
      size: "small" as const,
      margin: "dense" as const,
      error: Boolean(error),
      helperText: error ?? hint,
      disabled,
    },
    slotProps: {
      htmlInput: {
        required: Boolean(required),
        "aria-required": required || undefined,
      },
      formHelperText: error ? { role: "alert" } : {},
    },
  };
}

export function TextField({
  id,
  name,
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
  const { textFieldProps, slotProps } = useCommonProps({
    id,
    name,
    label,
    hint,
    error,
    required,
    disabled,
  });
  return (
    <MuiTextField
      {...textFieldProps}
      type={type}
      value={value}
      slotProps={{
        ...slotProps,
        htmlInput: {
          ...slotProps.htmlInput,
          maxLength,
          autoComplete,
        },
        inputLabel: { shrink: true },
      }}
      onChange={(event) => onChange(event.target.value)}
    />
  );
}

/**
 * Password control with the same accessibility contract as {@link TextField}. The value is never
 * prefilled, echoed or persisted; `autoComplete` distinguishes the current credential from a new
 * one so password managers behave.
 */
export function PasswordField({
  id,
  name,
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
  const { textFieldProps, slotProps } = useCommonProps({
    id,
    name,
    label,
    hint,
    error,
    required,
    disabled,
  });
  return (
    <MuiTextField
      {...textFieldProps}
      type="password"
      value={value}
      slotProps={{
        ...slotProps,
        htmlInput: { ...slotProps.htmlInput, autoComplete },
        inputLabel: { shrink: true },
      }}
      onChange={(event) => onChange(event.target.value)}
    />
  );
}

export function NumberField({
  id,
  name,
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
  const { textFieldProps, slotProps } = useCommonProps({
    id,
    name,
    label,
    hint,
    error,
    required,
    disabled,
  });
  return (
    <MuiTextField
      {...textFieldProps}
      type="number"
      value={value}
      slotProps={{
        ...slotProps,
        htmlInput: {
          ...slotProps.htmlInput,
          inputMode: "decimal",
          min,
          max,
          step: step ?? "any",
        },
        inputLabel: { shrink: true },
      }}
      onChange={(event) => onChange(event.target.value)}
    />
  );
}

export function SelectField({
  id,
  name,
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
  const { textFieldProps, slotProps } = useCommonProps({
    id,
    name,
    label,
    hint,
    error,
    required,
    disabled,
  });
  return (
    <MuiTextField
      {...textFieldProps}
      select
      value={value}
      slotProps={{
        ...slotProps,
        inputLabel: { shrink: true },
        select: {
          native: true,
          inputProps: {
            required: Boolean(required),
            "aria-required": required || undefined,
          },
        },
      }}
      onChange={(event) => onChange(event.target.value)}
    >
      {options.map((option) => (
        <option key={option.value} value={option.value}>
          {option.label}
        </option>
      ))}
    </MuiTextField>
  );
}

export function TextAreaField({
  id,
  name,
  label,
  value,
  onChange,
  hint,
  error,
  required,
  disabled,
  rows = 3,
  maxLength,
}: BaseFieldProps & {
  value: string;
  onChange: (value: string) => void;
  rows?: number;
  maxLength?: number;
}) {
  const { textFieldProps, slotProps } = useCommonProps({
    id,
    name,
    label,
    hint,
    error,
    required,
    disabled,
  });
  return (
    <MuiTextField
      {...textFieldProps}
      multiline
      minRows={rows}
      value={value}
      slotProps={{
        ...slotProps,
        htmlInput: { ...slotProps.htmlInput, maxLength },
        inputLabel: { shrink: true },
      }}
      onChange={(event) => onChange(event.target.value)}
    />
  );
}

export function CheckboxField({
  label,
  checked,
  onChange,
  hint,
  error,
  disabled,
}: {
  label: ReactNode;
  checked: boolean;
  onChange: (checked: boolean) => void;
  hint?: string;
  error?: string;
  disabled?: boolean;
}) {
  const id = useId();
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [hintId, errorId].filter(Boolean).join(" ") || undefined;
  return (
    <div>
      <FormControlLabel
        control={
          <Checkbox
            id={id}
            checked={checked}
            disabled={disabled}
            onChange={(event) => onChange(event.target.checked)}
            slotProps={{ input: { "aria-describedby": describedBy } }}
          />
        }
        label={label}
      />
      {hint ? (
        <Typography id={hintId} variant="caption" color="text.secondary" sx={{ display: "block" }}>
          {hint}
        </Typography>
      ) : null}
      {error ? (
        <Typography
          id={errorId}
          variant="caption"
          color="error"
          role="alert"
          sx={{ display: "block" }}
        >
          {error}
        </Typography>
      ) : null}
    </div>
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
