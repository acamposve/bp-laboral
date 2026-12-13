import type { ReactNode } from "react";

/**
 * Shared layout for the anonymous screens (sign-in and trial registration). The left column
 * carries the product story; the right column is the task card. On narrow screens the card
 * moves below the introduction and keeps the same heading order.
 */
export function AuthScreen({
  titleId,
  eyebrow,
  title,
  lede,
  points,
  children,
}: {
  titleId: string;
  eyebrow: string;
  title: string;
  lede: string;
  points: string[];
  children: ReactNode;
}) {
  return (
    <section className="auth" aria-labelledby={titleId}>
      <div className="auth-intro">
        <p className="eyebrow">{eyebrow}</p>
        <h1 id={titleId} tabIndex={-1}>
          {title}
        </h1>
        <p className="lede">{lede}</p>
        <ul className="auth-points">
          {points.map((point) => (
            <li key={point}>{point}</li>
          ))}
        </ul>
      </div>
      <div className="panel auth-card">{children}</div>
    </section>
  );
}
