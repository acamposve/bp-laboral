import { api } from "./client";
import { ApiError } from "./session";

import type { components } from "./schema";

export type OrganizationDepartment = components["schemas"]["ApiOrganizationDepartmentView"];
export type ValuationRow = components["schemas"]["ApiValuationRowView"];
export type SalaryBand = components["schemas"]["ApiSalaryBandView"];
export type SalaryBandRow = components["schemas"]["ApiSalaryBandRowView"];
export type PeriodRow = components["schemas"]["ApiPeriodView"];
export type PayrollRow = components["schemas"]["ApiPayrollEntryView"];
export type BenefitRow = components["schemas"]["ApiBenefitRowView"];
export type PerformanceRow = components["schemas"]["ApiPerformanceRowView"];
export type CompensationResult = components["schemas"]["ApiCompensationResultView"];

function failure(status: number): ApiError {
  return new ApiError(status, status === 403 ? "No tiene permisos para esta sección." : "No se pudieron cargar los datos.");
}

function ensure<T>(data: T | undefined, response: Response): T {
  if (!response.ok || data === undefined) throw failure(response.status);
  return data;
}

export async function getOrganization(): Promise<OrganizationDepartment[]> {
  const { data, response } = await api.GET("/api/v1/organization");
  return ensure(data, response);
}

export async function getValuations(): Promise<ValuationRow[]> {
  const { data, response } = await api.GET("/api/v1/valuations");
  return ensure(data, response);
}

export async function getSalaryBands(category: 1 | 2): Promise<SalaryBand | null> {
  const { data, response } = await api.GET("/api/v1/salary-bands/{category}", {
    params: { path: { category } },
  });
  if (response.status === 404) return null;
  return ensure(data, response);
}

export async function getPeriods(kind: 1 | 2): Promise<PeriodRow[]> {
  const { data, response } = await api.GET("/api/v1/periods/{kind}", {
    params: { path: { kind } },
  });
  return ensure(data, response);
}

export async function getPayroll(periodId: number): Promise<PayrollRow[]> {
  const { data, response } = await api.GET("/api/v1/payroll/{periodId}", {
    params: { path: { periodId } },
  });
  return ensure(data, response);
}

export async function getBenefits(): Promise<BenefitRow[]> {
  const { data, response } = await api.GET("/api/v1/benefits");
  return ensure(data, response);
}

export async function getPerformance(): Promise<PerformanceRow[]> {
  const { data, response } = await api.GET("/api/v1/performance");
  return ensure(data, response);
}

export async function getResults(periodId: number): Promise<CompensationResult | null> {
  const { data, response } = await api.GET("/api/v1/results/{periodId}", {
    params: { path: { periodId } },
  });
  if (response.status === 404) return null;
  return ensure(data, response);
}
