import Box from "@mui/material/Box";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

export type KpiTone = "neutral" | "success" | "warning" | "error" | "primary";

/**
 * Row of summary KPI cards under the page header. Values are plain numbers/strings derived by
 * the screen from data it already loaded — this component never computes business figures. The
 * grid is responsive: 1 column on mobile, 2 on small tablets and up to 4 on desktop.
 */
export function KpiRow({
  items,
}: {
  items: { label: string; value: ReactNode; detail?: string; tone?: KpiTone }[];
}) {
  return (
    <Box
      sx={{
        display: "grid",
        gridTemplateColumns: {
          xs: "1fr",
          sm: "repeat(2, minmax(0, 1fr))",
          lg: "repeat(4, minmax(0, 1fr))",
        },
        gap: 2,
        mb: 2.5,
      }}
    >
      {items.map((item) => (
        <KpiCard key={item.label} item={item} />
      ))}
    </Box>
  );
}

function KpiCard({
  item,
}: {
  item: { label: string; value: ReactNode; detail?: string; tone?: KpiTone };
}) {
  const { label, value, detail, tone } = item;
  const valueColor =
    tone === "success"
      ? "success.main"
      : tone === "warning"
        ? "warning.main"
        : tone === "error"
          ? "error.main"
          : "text.primary";
  return (
    <Card sx={{ height: "100%" }}>
      <CardContent sx={{ py: 1.75, "&:last-child": { pb: 1.75 } }}>
        <Typography variant="caption" color="text.secondary" sx={{ display: "block", mb: 0.5 }}>
          {label}
        </Typography>
        <Typography variant="h4" component="p" sx={{ color: valueColor, fontWeight: 700, mb: 0 }}>
          {value}
        </Typography>
        {detail ? (
          <Typography variant="caption" color="text.secondary">
            {detail}
          </Typography>
        ) : null}
      </CardContent>
    </Card>
  );
}
