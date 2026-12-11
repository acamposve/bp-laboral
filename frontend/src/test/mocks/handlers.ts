import { http, HttpResponse } from "msw";

/**
 * Synthetic-only API mocks (A-002). Handlers return fabricated data with no relation to
 * any real tenant, person, salary or credential. Extend per screen as React slices ship.
 */
export const handlers = [
  http.get("/api/v1/ping", () =>
    HttpResponse.json({ status: "ok", correlationId: "synthetic-correlation-id" }),
  ),
];
