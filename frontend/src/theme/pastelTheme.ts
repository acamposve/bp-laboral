import { createTheme } from "@mui/material/styles";

/**
 * BPlaboral pastel light palette (A-006, UI-3/UI-4).
 *
 * Single light theme by owner decision: there is no dark scheme and no customizer. The palette is
 * inspired by the soft Mantis/Ant Design ramps but every value below is a project-owned design
 * token. The contrast pairs are asserted in `pastelTheme.test.ts` against WCAG 2.2 AA.
 */
export const pastelTokens = {
  background: "#f8fafc",
  paper: "#ffffff",
  surfaceTint: "#eef4fb",
  surfaceTintStrong: "#e3edf8",
  hover: "#f7faff",
  borderSoft: "#dfe7f0",
  borderStrong: "#cfd9e5",
  /** Input/control outline: >= 3:1 against paper, page background and the tinted surface. */
  inputBorder: "#74879e",
  textPrimary: "#1f2a37",
  textSecondary: "#4b5a6b",
  textDisabled: "#5f6f82",
  primaryMain: "#2f6fb3",
  primaryDark: "#245a93",
  primaryLight: "#8fb4da",
  primaryPastel: "#e6f0fb",
  primaryPastelStrong: "#d3e4f6",
  primaryContrast: "#ffffff",
  secondaryMain: "#5b6b82",
  secondaryDark: "#455368",
  secondaryLight: "#b8c2cf",
  secondaryContrast: "#ffffff",
  successMain: "#2f7d4f",
  successDark: "#1f5c39",
  successLight: "#e7f4ec",
  successContrast: "#ffffff",
  warningMain: "#9a5b00",
  warningDark: "#7a4700",
  warningLight: "#fdf3e2",
  warningContrast: "#ffffff",
  errorMain: "#b3261e",
  errorDark: "#8c1d18",
  errorLight: "#fbe9e7",
  errorContrast: "#ffffff",
  infoMain: "#22708a",
  infoDark: "#185567",
  infoLight: "#e8f5f8",
  infoContrast: "#ffffff",
  divider: "#dfe7f0",
  focus: "#2f6fb3",

  // Layout tokens (UI redesign phase 1): shared card/control geometry so every screen composes
  // the same SaaS look. Pure presentation values; no colour contrast depends on them.
  radiusCard: 14,
  radiusControl: 10,
  shadowCard: "0 1px 2px rgb(31 42 55 / 0.06), 0 8px 24px -20px rgb(31 42 55 / 0.25)",
  tableHeaderBg: "#eef4fb",
  pageMaxWidth: 1180,
} as const;

const bodyFont =
  '"Public Sans", system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif';

export const pastelTheme = createTheme({
  palette: {
    // Owner decision A-006: one light theme only. No dark scheme is created.
    mode: "light",
    primary: {
      light: pastelTokens.primaryLight,
      main: pastelTokens.primaryMain,
      dark: pastelTokens.primaryDark,
      contrastText: pastelTokens.primaryContrast,
    },
    secondary: {
      light: pastelTokens.secondaryLight,
      main: pastelTokens.secondaryMain,
      dark: pastelTokens.secondaryDark,
      contrastText: pastelTokens.secondaryContrast,
    },
    success: {
      light: pastelTokens.successLight,
      main: pastelTokens.successMain,
      dark: pastelTokens.successDark,
      contrastText: pastelTokens.successContrast,
    },
    warning: {
      light: pastelTokens.warningLight,
      main: pastelTokens.warningMain,
      dark: pastelTokens.warningDark,
      contrastText: pastelTokens.warningContrast,
    },
    error: {
      light: pastelTokens.errorLight,
      main: pastelTokens.errorMain,
      dark: pastelTokens.errorDark,
      contrastText: pastelTokens.errorContrast,
    },
    info: {
      light: pastelTokens.infoLight,
      main: pastelTokens.infoMain,
      dark: pastelTokens.infoDark,
      contrastText: pastelTokens.infoContrast,
    },
    background: {
      default: pastelTokens.background,
      paper: pastelTokens.paper,
    },
    text: {
      primary: pastelTokens.textPrimary,
      secondary: pastelTokens.textSecondary,
      disabled: pastelTokens.textDisabled,
    },
    divider: pastelTokens.divider,
    action: {
      hover: pastelTokens.hover,
      selected: pastelTokens.primaryPastel,
      focus: pastelTokens.focus,
    },
  },
  typography: {
    fontFamily: bodyFont,
    h1: { fontSize: "1.875rem", fontWeight: 700, lineHeight: 1.2, letterSpacing: "-0.02em" },
    h2: { fontSize: "1.5rem", fontWeight: 600, lineHeight: 1.25, letterSpacing: "-0.01em" },
    h3: { fontSize: "1.2rem", fontWeight: 600, lineHeight: 1.3 },
    h4: { fontSize: "1.05rem", fontWeight: 600, lineHeight: 1.35 },
    h5: { fontSize: "1rem", fontWeight: 600, lineHeight: 1.4 },
    h6: { fontSize: "0.95rem", fontWeight: 600, lineHeight: 1.4 },
    body1: { fontSize: "0.95rem", lineHeight: 1.6 },
    body2: { fontSize: "0.875rem", lineHeight: 1.55 },
    button: { fontWeight: 600, textTransform: "none" },
    caption: { fontSize: "0.8rem", lineHeight: 1.5 },
  },
  shape: {
    borderRadius: 12,
  },
  components: {
    MuiCssBaseline: {
      styleOverrides: {
        body: {
          backgroundColor: pastelTokens.background,
          color: pastelTokens.textPrimary,
          fontFamily: bodyFont,
        },
        // Respect the user's reduced-motion preference even for MUI/Emotion transitions.
        "@media (prefers-reduced-motion: reduce)": {
          "*, *::before, *::after": {
            animationDuration: "0.01ms !important",
            animationIterationCount: "1 !important",
            transitionDuration: "0.01ms !important",
            scrollBehavior: "auto !important",
          },
        },
      },
    },
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: {
        root: {
          borderRadius: 10,
          fontWeight: 600,
          textTransform: "none",
          paddingInline: 16,
        },
      },
    },
    MuiPaper: {
      styleOverrides: {
        root: {
          backgroundImage: "none",
        },
      },
    },
    MuiCard: {
      styleOverrides: {
        root: {
          borderRadius: pastelTokens.radiusCard,
          border: `1px solid ${pastelTokens.borderSoft}`,
          boxShadow: pastelTokens.shadowCard,
        },
      },
    },
    MuiCardContent: {
      styleOverrides: {
        root: {
          padding: 20,
          "&:last-child": { paddingBottom: 20 },
        },
      },
    },
    MuiAppBar: {
      defaultProps: { color: "inherit", elevation: 0 },
      styleOverrides: {
        root: {
          backgroundColor: pastelTokens.paper,
          color: pastelTokens.textPrimary,
          borderBottom: `1px solid ${pastelTokens.borderSoft}`,
          boxShadow: "none",
        },
      },
    },
    MuiToolbar: {
      styleOverrides: {
        root: {
          minHeight: 64,
        },
      },
    },
    MuiDrawer: {
      styleOverrides: {
        paper: {
          backgroundColor: pastelTokens.paper,
          borderRight: `1px solid ${pastelTokens.borderSoft}`,
        },
      },
    },
    MuiListItemButton: {
      styleOverrides: {
        root: {
          borderRadius: 10,
          margin: "2px 8px",
          minHeight: 42,
          "&.Mui-selected": {
            backgroundColor: pastelTokens.primaryPastel,
            color: pastelTokens.primaryDark,
            "&:hover": { backgroundColor: pastelTokens.primaryPastelStrong },
          },
          "&:hover": { backgroundColor: pastelTokens.hover },
        },
      },
    },
    MuiListItemIcon: {
      styleOverrides: {
        root: {
          minWidth: 36,
          color: "inherit",
        },
      },
    },
    MuiListSubheader: {
      styleOverrides: {
        root: {
          backgroundColor: "transparent",
          color: pastelTokens.textSecondary,
          fontWeight: 600,
          letterSpacing: "0.08em",
          textTransform: "uppercase",
          fontSize: "0.68rem",
          lineHeight: "2.4em",
        },
      },
    },
    MuiTable: {
      styleOverrides: {
        root: {
          "& caption": {
            captionSide: "top",
            textAlign: "left",
            padding: "0 0 12px",
            color: pastelTokens.textSecondary,
            fontSize: "0.875rem",
            lineHeight: 1.5,
          },
        },
      },
    },
    MuiTableContainer: {
      styleOverrides: {
        root: {
          border: `1px solid ${pastelTokens.borderSoft}`,
          borderRadius: 12,
          backgroundColor: pastelTokens.paper,
        },
      },
    },
    MuiTableCell: {
      styleOverrides: {
        root: {
          padding: "10px 12px",
          borderBottom: `1px solid ${pastelTokens.divider}`,
        },
        head: {
          backgroundColor: pastelTokens.tableHeaderBg,
          color: pastelTokens.textPrimary,
          fontWeight: 600,
          fontSize: "0.8rem",
          letterSpacing: "0.01em",
        },
        body: {
          fontSize: "0.875rem",
        },
      },
    },
    MuiTableRow: {
      styleOverrides: {
        root: {
          "&:hover": { backgroundColor: pastelTokens.hover },
        },
      },
    },
    MuiAlert: {
      styleOverrides: {
        root: {
          borderRadius: 12,
          alignItems: "center",
        },
        colorSuccess: {
          backgroundColor: pastelTokens.successLight,
          color: pastelTokens.successDark,
          "& .MuiAlert-icon": { color: pastelTokens.successMain },
        },
        colorWarning: {
          backgroundColor: pastelTokens.warningLight,
          color: pastelTokens.warningDark,
          "& .MuiAlert-icon": { color: pastelTokens.warningMain },
        },
        colorError: {
          backgroundColor: pastelTokens.errorLight,
          color: pastelTokens.errorDark,
          "& .MuiAlert-icon": { color: pastelTokens.errorMain },
        },
        colorInfo: {
          backgroundColor: pastelTokens.infoLight,
          color: pastelTokens.infoDark,
          "& .MuiAlert-icon": { color: pastelTokens.infoMain },
        },
      },
    },
    MuiChip: {
      styleOverrides: {
        root: {
          borderRadius: 8,
          fontWeight: 600,
        },
        colorDefault: {
          backgroundColor: pastelTokens.surfaceTint,
          color: pastelTokens.textPrimary,
        },
        colorPrimary: {
          backgroundColor: pastelTokens.primaryPastel,
          color: pastelTokens.primaryDark,
        },
        colorSuccess: {
          backgroundColor: pastelTokens.successLight,
          color: pastelTokens.successDark,
        },
        colorWarning: {
          backgroundColor: pastelTokens.warningLight,
          color: pastelTokens.warningDark,
        },
        colorError: {
          backgroundColor: pastelTokens.errorLight,
          color: pastelTokens.errorDark,
        },
        colorInfo: {
          backgroundColor: pastelTokens.infoLight,
          color: pastelTokens.infoDark,
        },
      },
    },
    MuiOutlinedInput: {
      defaultProps: {
        size: "small",
      },
      styleOverrides: {
        root: {
          borderRadius: 10,
          backgroundColor: pastelTokens.paper,
          "&:hover .MuiOutlinedInput-notchedOutline": {
            borderColor: pastelTokens.primaryMain,
          },
          "&.Mui-focused .MuiOutlinedInput-notchedOutline": {
            borderColor: pastelTokens.primaryMain,
            borderWidth: 2,
          },
        },
        notchedOutline: {
          borderColor: pastelTokens.inputBorder,
        },
      },
    },
    MuiInputLabel: {
      defaultProps: {
        // Fixed label above the field: no floating label cutting the top border.
        shrink: true,
      },
      styleOverrides: {
        root: {
          color: pastelTokens.textSecondary,
          position: "relative",
          transform: "none",
        },
      },
    },
    MuiFormHelperText: {
      styleOverrides: {
        root: {
          marginLeft: 0,
        },
      },
    },
    MuiLink: {
      styleOverrides: {
        root: {
          color: pastelTokens.primaryDark,
          fontWeight: 500,
          textUnderlineOffset: "2px",
        },
      },
    },
    MuiBreadcrumbs: {
      styleOverrides: {
        root: {
          color: pastelTokens.textSecondary,
          fontSize: "0.875rem",
        },
        separator: {
          color: pastelTokens.textSecondary,
        },
      },
    },
    MuiDivider: {
      styleOverrides: {
        root: {
          borderColor: pastelTokens.borderSoft,
        },
      },
    },
    MuiSkeleton: {
      styleOverrides: {
        root: {
          backgroundColor: pastelTokens.surfaceTintStrong,
        },
      },
    },
    MuiDialog: {
      styleOverrides: {
        paper: {
          borderRadius: 16,
          border: `1px solid ${pastelTokens.borderSoft}`,
        },
      },
    },
  },
});
