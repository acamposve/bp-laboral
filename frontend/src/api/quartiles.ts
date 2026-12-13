import { api } from "./client";
import { ApiError } from "./session";

import type { components } from "./schema";

export type QuartileView = components["schemas"]["ApiQuartileView"];
export type QuartileBucket = components["schemas"]["ApiQuartileBucketView"];
export type QuartileJob = components["schemas"]["ApiQuartileJobView"];

/**
 * T3-11: approved fraction-of-maximum quartiles for one payroll period, optionally narrowed to
 * one department. The server resolves the tenant and every value; the SPA never derives a bucket
 * or a maximum on the client.
 */
export async function getQuartiles(
  periodId: number,
  departmentId?: number,
): Promise<QuartileView | null> {
  const { data, response } = await api.GET("/api/v1/quartiles/{periodId}", {
    params: {
      path: { periodId },
      query: departmentId === undefined ? {} : { departmentId },
    },
  });
  if (response.status === 404) return null;
  if (!response.ok || !data) {
    throw new ApiError(
      response.status,
      response.status === 403
        ? "No tiene permisos para consultar los cuartiles."
        : "No se pudieron cargar los cuartiles.",
    );
  }
  return data;
}
