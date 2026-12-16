import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

/**
 * Standard page header for every screen: title, description and an optional right-side slot for
 * the screen's primary actions (and status chips via `meta`). It keeps the accessible contract
 * the pages already provide: a real `h1` with `tabIndex={-1}` as the screen's heading target.
 */
export function PageHeader({
  title,
  description,
  actions,
  meta,
}: {
  title: string;
  description?: string;
  actions?: ReactNode;
  meta?: ReactNode;
}) {
  return (
    <Box
      component="header"
      sx={{
        mb: 3,
        display: "flex",
        flexWrap: "wrap",
        alignItems: "flex-end",
        justifyContent: "space-between",
        gap: 1.5,
      }}
    >
      <Box sx={{ minWidth: 0 }}>
        <Typography variant="h1" component="h1" tabIndex={-1} sx={{ mb: 0.75 }}>
          {title}
        </Typography>
        {description ? (
          <Typography variant="body1" color="text.secondary">
            {description}
          </Typography>
        ) : null}
        {meta}
      </Box>
      {actions ? (
        <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexShrink: 0 }}>{actions}</Box>
      ) : null}
    </Box>
  );
}
