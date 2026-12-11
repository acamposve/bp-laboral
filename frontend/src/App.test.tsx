import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it } from "vitest";

import { App } from "./App";
import { runAxe } from "./test/axe";

describe("App shell (F0 scaffolding)", () => {
  it("renders the Spanish heading and skip link", () => {
    render(
      <MemoryRouter>
        <App />
      </MemoryRouter>,
    );

    const heading = screen.getByRole("heading", { level: 1, name: "BPlaboral" });
    expect(heading).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Saltar al contenido principal" })).toBeInTheDocument();
  });

  it("moves focus to the page heading when focused", () => {
    render(
      <MemoryRouter>
        <App />
      </MemoryRouter>,
    );

    const heading = screen.getByRole("heading", { level: 1, name: "BPlaboral" });
    heading.focus();
    expect(heading).toHaveFocus();
  });

  it("has no axe violations (WCAG 2.2 AA)", async () => {
    const { container } = render(
      <MemoryRouter>
        <App />
      </MemoryRouter>,
    );

    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });
});
