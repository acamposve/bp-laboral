import * as axe from "axe-core";

/**
 * Component-level accessibility helper (ADR 0003 §4): wraps axe-core's `run` so component
 * tests assert WCAG 2.2 AA rules against synthetic-only rendered output (A-002).
 * Usage: `const results = await axeScan(container); expect(results.violations).toEqual([]);`
 */
export function runAxe(element: Element) {
  return axe.run(element);
}
