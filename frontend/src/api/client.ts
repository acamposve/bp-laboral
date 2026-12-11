import createFetch from "openapi-fetch";

import type { paths } from "./schema";

/**
 * Typed same-origin API client (A-004 rule 2). Every state-changing request carries the
 * antiforgery token in the `X-CSRF-TOKEN` header; the token is read from the cookie the
 * server issues — the only value allowed in a JavaScript-readable cookie (constitution §5).
 */
function readCsrfToken(): string {
  const match = document.cookie.match(/(?:^|;\s*)XSRF-TOKEN=([^;]*)/);
  return match ? decodeURIComponent(match[1]) : "";
}

export const api = createFetch<paths>({
  baseUrl: "/api/v1",
  headers: {
    "X-CSRF-TOKEN": readCsrfToken(),
  },
});
