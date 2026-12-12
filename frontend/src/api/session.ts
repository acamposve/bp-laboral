import { api, setCsrfToken } from "./client";

import type { components } from "./schema";

export type ApiSession = components["schemas"]["ApiSessionView"];
export type ApiTenant = components["schemas"]["ApiTenantView"];
export type ApiIdentity = components["schemas"]["ApiIdentityView"];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

function messageFor(status: number): string {
  if (status === 401) return "La sesión no está iniciada o expiró.";
  if (status === 403) return "No tiene permisos para esta operación.";
  if (status === 400) return "Revise los datos enviados.";
  return "No se pudo completar la operación. Intente nuevamente.";
}

/** `code` extensions of the trial registration; an unknown code falls back to the status text. */
const REGISTRATION_ERROR_MESSAGES: Readonly<Record<string, string>> = {
  duplicate_email: "Ya existe una cuenta con esa dirección de correo.",
  invalid_email: "Escriba una dirección de correo válida, sin nombre visible ni espacios.",
  weak_password: "La contraseña no cumple la política mínima de longitud y composición.",
};

function registrationMessage(status: number, error: unknown): string {
  if (typeof error === "object" && error !== null) {
    const code = (error as { code?: unknown }).code;
    if (typeof code === "string" && REGISTRATION_ERROR_MESSAGES[code]) {
      return REGISTRATION_ERROR_MESSAGES[code];
    }
  }
  return messageFor(status);
}

export async function fetchCsrf(): Promise<string> {
  const { data, response } = await api.GET("/api/v1/auth/csrf");
  if (!response.ok || !data) {
    throw new ApiError(response.status, messageFor(response.status));
  }
  setCsrfToken(data.token);
  return data.token;
}

export async function fetchSession(): Promise<ApiSession | null> {
  const { data, response } = await api.GET("/api/v1/session");
  if (response.status === 401) return null;
  if (!response.ok || !data) {
    throw new ApiError(response.status, messageFor(response.status));
  }
  setCsrfToken(data.csrfToken);
  return data;
}

export async function signIn(email: string, password: string): Promise<ApiSession> {
  await fetchCsrf();
  const { data, response } = await api.POST("/api/v1/auth/sign-in", {
    body: { email, password },
  });
  if (!response.ok || !data) {
    throw new ApiError(response.status, messageFor(response.status));
  }
  setCsrfToken(data.csrfToken);
  return data;
}

/**
 * Trial self-registration. It answers the same session shape as sign-in, so the SPA treats it as
 * one flow: the CSRF token is fetched first (the command is anonymous but antiforgery-protected),
 * the issued token replaces the in-memory one, and the caller refreshes the context.
 */
export async function register(email: string, password: string): Promise<ApiSession> {
  await fetchCsrf();
  const { data, error, response } = await api.POST("/api/v1/auth/register", {
    body: { email, password },
  });
  if (!response.ok || !data) {
    throw new ApiError(response.status, registrationMessage(response.status, error));
  }
  setCsrfToken(data.csrfToken);
  return data;
}

export async function signOut(): Promise<void> {
  const { data, response } = await api.POST("/api/v1/auth/sign-out");
  if (response.ok && data) {
    setCsrfToken(data.csrfToken);
  }
}
