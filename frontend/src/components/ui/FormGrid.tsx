import Box from "@mui/material/Box";

import type { ReactNode } from "react";

/**
 * Standard responsive form grid: fields flow in 2 columns from `sm` up (3 columns for short
 * forms via `columns={3}`) and stack in one column on mobile. A field that must span the full
 * row (names, emails, text areas) sets `span={12}`; half-width fields use the default `span={6}`.
 * Pure layout: it never touches data, validation or the accessible field contract.
 */
export function FormGrid({
  children,
  columns = 2,
  sx,
}: {
  children: ReactNode;
  columns?: 2 | 3;
  sx?: Record<string, unknown>;
}) {
  return (
    <Box
      sx={{
        display: "grid",
        gridTemplateColumns: { xs: "1fr", sm: `repeat(${columns}, minmax(0, 1fr))` },
        columnGap: 2,
        rowGap: 0.5,
        ...sx,
      }}
    >
      {children}
    </Box>
  );
}

/** One grid area for a field; `span` is the number of columns it occupies (max = columns). */
export function FormItem({
  children,
  span = 1,
  columns = 2,
}: {
  children: ReactNode;
  span?: number;
  columns?: 2 | 3;
}) {
  const spanColumns = Math.min(Math.max(span, 1), columns);
  return (
    <Box
      sx={{
        gridColumn: {
          xs: "span 1",
          sm: `span ${spanColumns}`,
        },
        minWidth: 0,
      }}
    >
      {children}
    </Box>
  );
}
