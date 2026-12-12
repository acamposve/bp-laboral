import { useEffect, useState } from "react";
import type { ReactNode } from "react";

import { Banner, Loading } from "../Status";

export function useDomainData<T>(loader: () => Promise<T>, deps: unknown[] = []) {
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    void Promise.resolve()
      .then(loader)
      .then((value) => {
        if (active) setData(value);
      })
      .catch((cause: unknown) => {
        if (active) setError(cause instanceof Error ? cause.message : "No se pudieron cargar los datos.");
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
    // The caller supplies a stable list of primitive dependencies.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, deps);

  return { data, loading, error };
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

export function DataState({ loading, error, empty }: { loading: boolean; error: string | null; empty: boolean }) {
  if (loading) return <Loading label="Cargando datos…" />;
  if (error) return <ErrorAlert message={error} />;
  if (empty) return <p role="status">No hay datos para este tenant y periodo.</p>;
  return null;
}

export function ScoreBar({ score }: { score: number | string | null }) {
  const value = Number(score ?? 0);
  const width = Math.max(0, Math.min(100, value / 10));
  return (
    <svg role="img" aria-label={`Puntaje ${value} de 1000`} width="100" height="14" viewBox="0 0 100 14">
      <rect width="100" height="14" rx="3" fill="var(--surface-3)" />
      <rect width={width} height="14" rx="3" fill="var(--accent-600)" />
    </svg>
  );
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="panel" aria-labelledby={`${title}-heading`} style={{ marginTop: "1rem" }}>
      <h2 id={`${title}-heading`} className="panel-title">
        {title}
      </h2>
      {children}
    </section>
  );
}
