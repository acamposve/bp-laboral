import type { ReactNode } from "react";

import CssBaseline from "@mui/material/CssBaseline";
import { ThemeProvider } from "@mui/material/styles";

import { pastelTheme } from "./pastelTheme";

/**
 * Single light-theme provider (A-006). It deliberately does not use `useColorScheme` or any
 * stored preference: there is no dark theme and no runtime customizer in this application.
 */
export function PastelThemeProvider({ children }: { children: ReactNode }) {
  return (
    <ThemeProvider theme={pastelTheme}>
      <CssBaseline />
      {children}
    </ThemeProvider>
  );
}
