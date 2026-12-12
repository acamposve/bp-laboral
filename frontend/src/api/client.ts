import createFetch from "openapi-fetch";

import type { paths } from "./schema";

/**
 * Same-origin typed client (A-004). The session is an HttpOnly cookie; only the CSRF
 * request token is kept in memory and sent as X-CSRF-TOKEN on unsafe methods.
 */
let csrfToken = "";

export function setCsrfToken(token: string): void {
  csrfToken = token;
}

export function getCsrfToken(): string {
  return csrfToken;
}

export const api = createFetch<paths>({
  baseUrl: typeof window === "undefined" ? "" : window.location.origin,
});

api.use({
  onRequest({ request }) {
    const method = request.method.toUpperCase();
    if (method !== "GET" && method !== "HEAD" && method !== "OPTIONS" && csrfToken) {
      request.headers.set("X-CSRF-TOKEN", csrfToken);
    }
    return request;
  },
});
