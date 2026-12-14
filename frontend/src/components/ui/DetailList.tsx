import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

export type DetailItem = { label: string; value: ReactNode };

/**
 * Semantic description list (`dl`/`dt`/`dd`) rendered with MUI typography and a responsive two
 * column layout. Keeping the native description-list elements preserves the accessible reading
 * order that the pages already provide.
 */
export function DetailList({ items }: { items: DetailItem[] }) {
  return (
    <Box
      component="dl"
      sx={{
        display: "grid",
        gridTemplateColumns: { xs: "1fr", sm: "minmax(180px, 240px) 1fr" },
        columnGap: 2,
        rowGap: 1,
        margin: 0,
        alignItems: "baseline",
      }}
    >
      {items.map((item) => (
        <Box key={item.label} sx={{ display: "contents" }}>
          <Typography
            component="dt"
            variant="body2"
            color="text.secondary"
            sx={{ fontWeight: 600 }}
          >
            {item.label}
          </Typography>
          <Typography component="dd" variant="body2" sx={{ margin: 0, overflowWrap: "anywhere" }}>
            {item.value}
          </Typography>
        </Box>
      ))}
    </Box>
  );
}
