import "@testing-library/jest-dom/vitest";

import { cleanup } from "@testing-library/react";
import { afterAll, afterEach } from "vitest";

import { resetSyntheticSession } from "./mocks/handlers";
import { server } from "./mocks/server";

server.listen();
afterEach(() => {
  server.resetHandlers();
  resetSyntheticSession();
  cleanup();
});
afterAll(() => server.close());
