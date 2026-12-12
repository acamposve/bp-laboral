import { api } from "./client";
import { ApiError } from "./session";

import type { components } from "./schema";

/**
 * F5 read projections for the screens that were still Razor-only: company, account
 * administration and the four catalog/content sections. Each function returns server data
 * unchanged — the screens render it and never derive a value from it.
 */
export type CompanyProfile = components["schemas"]["ApiCompanyProfileView"];
export type SalaryScaleSummary = components["schemas"]["ApiSalaryScaleSummaryView"];
export type UserRow = components["schemas"]["ApiUserView"];
export type SharedCatalogItem = components["schemas"]["ApiSharedCatalogItemView"];
export type DocumentRow = components["schemas"]["ApiDocumentView"];
export type InterestLinkRow = components["schemas"]["ApiInterestLinkView"];
export type GlossaryEntryRow = components["schemas"]["ApiGlossaryEntryView"];
export type OnboardingOptions = components["schemas"]["ApiOnboardingOptionsView"];

function failure(status: number): ApiError {
  return new ApiError(
    status,
    status === 403 ? "No tiene permisos para esta sección." : "No se pudieron cargar los datos.",
  );
}

function ensure<T>(data: T | undefined, response: Response): T {
  if (!response.ok || data === undefined) throw failure(response.status);
  return data;
}

/** The company of the active tenant; `null` when it has not been configured yet. */
export async function getCompany(): Promise<CompanyProfile | null> {
  const { data, response } = await api.GET("/api/v1/company");
  if (response.status === 404) return null;
  return ensure(data, response);
}

export async function getUsers(): Promise<UserRow[]> {
  const { data, response } = await api.GET("/api/v1/users");
  return ensure(data, response);
}

/** Shared reference catalogs (read-only for customers, A-003); `type` narrows to one catalog. */
export async function getSharedCatalog(type?: 1 | 2 | 3 | 4): Promise<SharedCatalogItem[]> {
  const { data, response } = await api.GET("/api/v1/catalogs/shared", {
    params: type === undefined ? {} : { query: { type } },
  });
  return ensure(data, response);
}

export async function getDocuments(): Promise<DocumentRow[]> {
  const { data, response } = await api.GET("/api/v1/catalogs/documents");
  return ensure(data, response);
}

export async function getInterestLinks(): Promise<InterestLinkRow[]> {
  const { data, response } = await api.GET("/api/v1/catalogs/links");
  return ensure(data, response);
}

export async function getGlossary(): Promise<GlossaryEntryRow[]> {
  const { data, response } = await api.GET("/api/v1/catalogs/glossary");
  return ensure(data, response);
}

/**
 * F7/T1-03: the closed sector and product/service options the onboarding form may offer. They come
 * from the shared reference catalogs (`Companies.Create`), so the form never hard-codes them.
 */
export async function getOnboardingOptions(): Promise<OnboardingOptions> {
  const { data, response } = await api.GET("/api/v1/company/onboarding/options");
  return ensure(data, response);
}
