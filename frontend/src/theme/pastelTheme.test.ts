import { describe, expect, it } from "vitest";

import { pastelTheme, pastelTokens } from "./pastelTheme";

function channel(value: number): number {
  const normalized = value / 255;
  return normalized <= 0.04045 ? normalized / 12.92 : Math.pow((normalized + 0.055) / 1.055, 2.4);
}

function luminance(hex: string): number {
  const value = hex.replace("#", "");
  const red = channel(Number.parseInt(value.slice(0, 2), 16));
  const green = channel(Number.parseInt(value.slice(2, 4), 16));
  const blue = channel(Number.parseInt(value.slice(4, 6), 16));
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}

/** WCAG 2.2 contrast ratio between two opaque hex colours. */
function contrast(foreground: string, background: string): number {
  const first = luminance(foreground);
  const second = luminance(background);
  const lighter = Math.max(first, second);
  const darker = Math.min(first, second);
  return (lighter + 0.05) / (darker + 0.05);
}

type TextPair = { label: string; foreground: string; background: string; minimum: number };

const textPairs: TextPair[] = [
  {
    label: "primary text on the page background",
    foreground: pastelTokens.textPrimary,
    background: pastelTokens.background,
    minimum: 4.5,
  },
  {
    label: "primary text on a card",
    foreground: pastelTokens.textPrimary,
    background: pastelTokens.paper,
    minimum: 4.5,
  },
  {
    label: "secondary text on the page background",
    foreground: pastelTokens.textSecondary,
    background: pastelTokens.background,
    minimum: 4.5,
  },
  {
    label: "secondary text on a card",
    foreground: pastelTokens.textSecondary,
    background: pastelTokens.paper,
    minimum: 4.5,
  },
  {
    label: "secondary text on the tinted surface",
    foreground: pastelTokens.textSecondary,
    background: pastelTokens.surfaceTint,
    minimum: 4.5,
  },
  {
    label: "primary button label",
    foreground: pastelTokens.primaryContrast,
    background: pastelTokens.primaryMain,
    minimum: 4.5,
  },
  {
    label: "primary dark text on the pastel chip",
    foreground: pastelTokens.primaryDark,
    background: pastelTokens.primaryPastel,
    minimum: 4.5,
  },
  {
    label: "secondary button label",
    foreground: pastelTokens.secondaryContrast,
    background: pastelTokens.secondaryMain,
    minimum: 4.5,
  },
  {
    label: "success button label",
    foreground: pastelTokens.successContrast,
    background: pastelTokens.successMain,
    minimum: 4.5,
  },
  {
    label: "success alert body",
    foreground: pastelTokens.successDark,
    background: pastelTokens.successLight,
    minimum: 4.5,
  },
  {
    label: "warning button label",
    foreground: pastelTokens.warningContrast,
    background: pastelTokens.warningMain,
    minimum: 4.5,
  },
  {
    label: "warning alert body",
    foreground: pastelTokens.warningDark,
    background: pastelTokens.warningLight,
    minimum: 4.5,
  },
  {
    label: "error button label",
    foreground: pastelTokens.errorContrast,
    background: pastelTokens.errorMain,
    minimum: 4.5,
  },
  {
    label: "error alert body",
    foreground: pastelTokens.errorDark,
    background: pastelTokens.errorLight,
    minimum: 4.5,
  },
  {
    label: "info button label",
    foreground: pastelTokens.infoContrast,
    background: pastelTokens.infoMain,
    minimum: 4.5,
  },
  {
    label: "info alert body",
    foreground: pastelTokens.infoDark,
    background: pastelTokens.infoLight,
    minimum: 4.5,
  },
  {
    label: "primary link on a card",
    foreground: pastelTokens.primaryDark,
    background: pastelTokens.paper,
    minimum: 4.5,
  },
  {
    label: "disabled text on a card",
    foreground: pastelTokens.textDisabled,
    background: pastelTokens.paper,
    minimum: 4.5,
  },
  {
    label: "disabled text on the page background",
    foreground: pastelTokens.textDisabled,
    background: pastelTokens.background,
    minimum: 4.5,
  },
  {
    label: "disabled text on the tinted surface",
    foreground: pastelTokens.textDisabled,
    background: pastelTokens.surfaceTint,
    minimum: 4.5,
  },
];

describe("pastel light theme (A-006)", () => {
  it("is a single light theme with Public Sans and no dark scheme", () => {
    expect(pastelTheme.palette.mode).toBe("light");
    expect(pastelTheme.palette.background.default).toBe(pastelTokens.background);
    expect(pastelTheme.palette.background.paper).toBe(pastelTokens.paper);
    expect(pastelTheme.typography.fontFamily).toContain("Public Sans");
  });

  it.each(textPairs)("$label meets WCAG AA ($minimum:1)", ({ foreground, background, minimum }) => {
    expect(contrast(foreground, background)).toBeGreaterThanOrEqual(minimum);
  });

  it("keeps input borders at 3:1 on every surface they can sit on", () => {
    for (const background of [
      pastelTokens.paper,
      pastelTokens.background,
      pastelTokens.surfaceTint,
    ]) {
      expect(contrast(pastelTokens.inputBorder, background)).toBeGreaterThanOrEqual(3);
    }
  });
});
