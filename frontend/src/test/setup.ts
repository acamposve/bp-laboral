import "@testing-library/jest-dom/vitest";

import { configure } from "@testing-library/dom";
import { cleanup } from "@testing-library/react";
import { afterAll, afterEach } from "vitest";

import { resetSyntheticSession } from "./mocks/handlers";
import { server } from "./mocks/server";

configure({ asyncUtilTimeout: 5000 });

server.listen();
afterEach(() => {
  server.resetHandlers();
  resetSyntheticSession();
  cleanup();
});
afterAll(() => server.close());
