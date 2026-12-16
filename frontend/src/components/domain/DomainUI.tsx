import { useCallback, useEffect, useState } from "react";
import type { ReactNode } from "react";

import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";

import { pastelTokens } from "../../theme/pastelTheme";
import { Banner, Loading } from "../Status";
import { PanelCard } from "../ui/PanelCard";

type DomainState<T> = {
  status: "loading" | "ready" | "error";
  data: T | null;
  error: string | null;
};

/**
 * Loads one read projection and exposes `reload` so a successful mutation can refresh the panel
 * without a full page navigation. `reload` is the only place that synchronously flips the
 * status back to `loading`, which keeps the effect free of synchronous state updates.
 */
export function useDomainData<T>(loader: () => Promise<T>, deps: unknown[] = []) {
  const [state, setState] = useState<DomainState<T>>({
    status: "loading",
    data: null,
    error: null,
  });
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    let active = true;
    void Promise.resolve()
      .then(loader)
      .then((value) => {
        if (active) setState({ status: "ready", data: value, error: null });
      })
      .catch((cause: unknown) => {
        if (active) {
          setState({
            status: "error",
            data: null,
            error: cause instanceof Error ? cause.message : "No se pudieron cargar los datos.",
          });
        }
      });
    return () => {
      active = false;
    };
    // The caller supplies a stable list of primitive dependencies.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, revision]);

  const reload = useCallback(() => {
    setState((current) => ({ status: "loading", data: current.data, error: null }));
    setRevision((value) => value + 1);
  }, []);

  return { data: state.data, loading: state.status === "loading", error: state.error, reload };
}

export { PageHeader } from "../ui/PageHeader";

export function ErrorAlert({ message }: { message: string }) {
  return <Banner tone="error">{message}</Banner>;
}

export function DataState({
  loading,
  error,
  empty,
  emptyAction,
}: {
  loading: boolean;
  error: string | null;
  empty: boolean;
  /** Optional call-to-action shown inside the empty state (e.g. scroll to the creation panel). */
  emptyAction?: { label: string; onClick: () => void };
}) {
  if (loading) return <Loading label="Cargando datos…" />;
  if (error) return <ErrorAlert message={error} />;
  if (empty) {
    return (
      <Box role="status" sx={{ py: 3, textAlign: "center" }}>
        <Typography variant="h6" component="p" sx={{ mb: 0.5 }}>
          Sin datos todavía
        </Typography>
        <Typography variant="body2" color="text.secondary">
          Cree un periodo, registre una entrada o importe datos para este tenant.
        </Typography>
        {emptyAction ? (
          <Button
            variant="contained"
            size="small"
            sx={{ mt: 2 }}
            onClick={emptyAction.onClick}
          >
            {emptyAction.label}
          </Button>
        ) : null}
      </Box>
    );
  }
  return null;
}

export function ScoreBar({ score }: { score: number | string | null }) {
  const value = Number(score ?? 0);
  const width = Math.max(0, Math.min(100, value / 10));
  return (
    <svg
      role="img"
      aria-label={`Puntaje ${value} de 1000`}
      width="100"
      height="14"
      viewBox="0 0 100 14"
    >
      <rect width="100" height="14" rx="3" fill={pastelTokens.surfaceTintStrong} />
      <rect width={width} height="14" rx="3" fill={pastelTokens.primaryMain} />
    </svg>
  );
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return <PanelCard title={title}>{children}</PanelCard>;
}
