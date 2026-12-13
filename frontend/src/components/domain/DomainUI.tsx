import { useCallback, useEffect, useState } from "react";
import type { ReactNode } from "react";

import { Banner, Loading } from "../Status";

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

export function PageHeader({ title, description }: { title: string; description: string }) {
  return (
    <header>
      <h1 tabIndex={-1}>{title}</h1>
      <p className="field-hint">{description}</p>
    </header>
  );
}

export function ErrorAlert({ message }: { message: string }) {
  return <Banner tone="error">{message}</Banner>;
}

export function DataState({
  loading,
  error,
  empty,
}: {
  loading: boolean;
  error: string | null;
  empty: boolean;
}) {
  if (loading) return <Loading label="Cargando datos…" />;
  if (error) return <ErrorAlert message={error} />;
  if (empty) {
    return (
      <div className="empty-state" role="status">
        <p className="panel-title">Sin datos todavía</p>
        <p className="field-hint">
          Cree un periodo, registre una entrada o importe datos para este tenant.
        </p>
      </div>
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
      <rect width="100" height="14" rx="3" fill="var(--surface-3)" />
      <rect width={width} height="14" rx="3" fill="var(--accent-600)" />
    </svg>
  );
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="panel stack-top" aria-labelledby={`${title}-heading`}>
      <h2 id={`${title}-heading`} className="panel-title">
        {title}
      </h2>
      {children}
    </section>
  );
}
