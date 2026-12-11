import { setupServer } from "msw/node";

import { handlers } from "./handlers";

/** MSW request-interception server for component tests (synthetic data only, A-002). */
export const server = setupServer(...handlers);
