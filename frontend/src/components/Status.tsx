import type { ReactNode } from "react";

/** Non-blocking inline notice (info/warn/error) with an accessible role. */
export function Banner({
  tone,
  children,
}: {
  tone: "info" | "warn" | "error";
  children: ReactNode;
}) {
  return (
    <div className={`banner banner-${tone}`} role={tone === "error" ? "alert" : "status"}>
      {children}
    </div>
  );
}

/** Empty state for panels without data (synthetic-only content, A-002). */
export function EmptyState({ title, hint }: { title: string; hint?: string }) {
  return (
    <div className="empty-state">
      <p className="panel-title">{title}</p>
      {hint ? <p className="field-hint">{hint}</p> : null}
    </div>
  );
}

/** Loading state announced politely to assistive technology. */
export function Loading({ label }: { label: string }) {
  return (
    <p role="status" aria-live="polite">
      {label}
    </p>
  );
}
