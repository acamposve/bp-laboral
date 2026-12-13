import { api } from "./client";
import { ApiError } from "./session";

import type { components } from "./schema";

export type IndicatorView = components["schemas"]["ApiIndicatorView"];
export type IndicatorItem = components["schemas"]["ApiIndicatorItemView"];

/** T3-10: approved job-level indicator catalog for one payroll period. */
export async function getIndicators(periodId: number): Promise<IndicatorView | null> {
  const { data, response } = await api.GET("/api/v1/indicators/{periodId}", {
    params: { path: { periodId } },
  });
  if (response.status === 404) return null;
  if (!response.ok || !data) {
    throw new ApiError(
      response.status,
      response.status === 403
        ? "No tiene permisos para consultar los indicadores."
        : "No se pudieron cargar los indicadores.",
    );
  }
  return data;
}
