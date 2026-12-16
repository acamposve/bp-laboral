import Box from "@mui/material/Box";
import Drawer from "@mui/material/Drawer";
import IconButton from "@mui/material/IconButton";
import Typography from "@mui/material/Typography";
import CloseIcon from "@mui/icons-material/Close";
import { useEffect, useId, useRef } from "react";

import type { FormEvent, ReactNode } from "react";

import { Button } from "./Button";
import { MutationFeedback } from "./MutationFeedback";

/**
 * Standard right-side drawer (480px, full width on mobile) that takes every create/edit form out
 * of the main page flow. Structure: header (title + close), scrollable body, fixed footer with
 * Cancel/Save. Focus moves to the first field on open and returns to the trigger on close;
 * Escape closes and MUI's Modal traps focus while open. The drawer renders the `<form>` itself,
 * so the footer's Save button submits it via the `form` attribute.
 */
export function FormDrawer({
  open,
  title,
  onClose,
  onSubmit,
  pending = false,
  saveLabel = "Guardar",
  cancelLabel = "Cancelar",
  error = null,
  success = null,
  children,
}: {
  open: boolean;
  title: string;
  onClose: () => void;
  /** Submit handler for the drawer's form; the drawer renders the <form> itself. */
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  pending?: boolean;
  saveLabel?: string;
  cancelLabel?: string;
  error?: string | null;
  success?: string | null;
  children: ReactNode;
}) {
  const bodyRef = useRef<HTMLDivElement>(null);
  const previouslyFocused = useRef<HTMLElement | null>(null);
  const drawerId = useId();
  const titleId = `${drawerId}-title`;
  const formId = `${drawerId}-form`;

  useEffect(() => {
    if (!open) return;
    previouslyFocused.current = document.activeElement as HTMLElement | null;
    // Move focus to the first focusable element inside the body (usually the first field).
    const firstField = bodyRef.current?.querySelector<HTMLElement>(
      "input, select, textarea",
    );
    firstField?.focus();
    return () => {
      previouslyFocused.current?.focus?.();
    };
  }, [open]);

  return (
    <Drawer
      anchor="right"
      open={open}
      onClose={onClose}
      slotProps={{
        paper: {
          sx: { width: { xs: "100%", sm: 480 }, display: "flex", flexDirection: "column" },
        },
        backdrop: { "aria-hidden": true },
      }}
    >
      <Box
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        sx={{ display: "flex", flexDirection: "column", flex: 1, minHeight: 0 }}
      >
        <Box
          component="header"
          sx={{
            display: "flex",
            alignItems: "center",
            justifyContent: "space-between",
            px: 2.5,
            py: 1.5,
            borderBottom: 1,
            borderColor: "divider",
          }}
        >
          <Typography id={titleId} variant="h2" component="h2" sx={{ fontSize: 20 }}>
            {title}
          </Typography>
          <IconButton aria-label="Cerrar formulario" onClick={onClose} size="small">
            <CloseIcon />
          </IconButton>
        </Box>
        <Box ref={bodyRef} sx={{ overflowY: "auto", flex: 1, px: 2.5, py: 2 }}>
          <MutationFeedback error={error} success={success} />
          <form
            id={formId}
            onSubmit={(event) => {
              event.preventDefault();
              onSubmit(event);
            }}
            noValidate
          >
            {children}
          </form>
        </Box>
        <Box
          component="footer"
          sx={{
            px: 2.5,
            py: 1.5,
            borderTop: 1,
            borderColor: "divider",
            display: "flex",
            gap: 1,
            justifyContent: "flex-end",
          }}
        >
          <Button className="button button-secondary" type="button" onClick={onClose}>
            {cancelLabel}
          </Button>
          <Button
            className="button"
            type="submit"
            form={formId}
            disabled={pending}
            aria-busy={pending}
          >
            {pending ? "Guardando…" : saveLabel}
          </Button>
        </Box>
      </Box>
    </Drawer>
  );
}
