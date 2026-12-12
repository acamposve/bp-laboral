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

export async function fetchCsrf(): Promise<string> {
  console.log("csrf base", window.location.origin);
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

export async function signOut(): Promise<void> {
  const { data, response } = await api.POST("/api/v1/auth/sign-out");
  if (response.ok && data) {
    setCsrfToken(data.csrfToken);
  }
}
