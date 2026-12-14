import MuiButton from "@mui/material/Button";
import type { ButtonProps } from "@mui/material/Button";

/**
 * MUI button that keeps the legacy visual variants (`button-secondary`, `button-ghost`,
 * `button-sm`, `button-block`) used across the domain panels. The old class names no longer style
 * anything; they are translated to the equivalent MUI variant/size/width so existing call sites
 * change one tag, not their layout contract.
 */
export function Button({ className, variant, size, fullWidth, type, ...rest }: ButtonProps) {
  const legacy = className ?? "";
  const resolvedVariant =
    variant ??
    (legacy.includes("button-secondary")
      ? "outlined"
      : legacy.includes("button-ghost")
        ? "text"
        : "contained");
  const resolvedSize = size ?? (legacy.includes("button-sm") ? "small" : "medium");
  const resolvedFullWidth = fullWidth ?? legacy.includes("button-block");

  return (
    <MuiButton
      variant={resolvedVariant}
      size={resolvedSize}
      fullWidth={resolvedFullWidth}
      // Native <button> defaults to submit inside a form; MUI defaults to button. Preserve the
      // existing behaviour at every call site; explicit type="button" remains explicit.
      type={type ?? "submit"}
      {...rest}
    />
  );
}
