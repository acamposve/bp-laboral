import Box from "@mui/material/Box";
import Paper from "@mui/material/Paper";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

/**
 * Shared layout for the anonymous screens (sign-in and trial registration). The left column
 * carries the product story; the right column is the task card. On narrow screens the card
 * moves below the introduction and keeps the same heading order.
 */
export function AuthScreen({
  titleId,
  eyebrow,
  title,
  lede,
  points,
  children,
}: {
  titleId: string;
  eyebrow: string;
  title: string;
  lede: string;
  points: string[];
  children: ReactNode;
}) {
  return (
    <Box
      component="section"
      aria-labelledby={titleId}
      sx={{
        display: "grid",
        gridTemplateColumns: { xs: "1fr", md: "minmax(0, 1fr) minmax(0, 440px)" },
        gap: { xs: 3, md: 5 },
        alignItems: "center",
        maxWidth: 1080,
        mx: "auto",
        py: { xs: 2, md: 5 },
      }}
    >
      <Box>
        <Typography
          variant="overline"
          sx={{ color: "primary.dark", fontWeight: 700, letterSpacing: "0.12em" }}
        >
          {eyebrow}
        </Typography>
        <Typography variant="h1" component="h1" id={titleId} tabIndex={-1} sx={{ mt: 1, mb: 1.5 }}>
          {title}
        </Typography>
        <Typography variant="body1" color="text.secondary" sx={{ mb: 2.5, maxWidth: 560 }}>
          {lede}
        </Typography>
        <Box component="ul" sx={{ m: 0, pl: 2.5, color: "text.secondary" }}>
          {points.map((point) => (
            <Typography component="li" key={point} variant="body2" sx={{ mb: 1 }}>
              {point}
            </Typography>
          ))}
        </Box>
      </Box>
      <Paper
        elevation={0}
        sx={{
          p: { xs: 2.5, sm: 4 },
          border: 1,
          borderColor: "divider",
          borderRadius: 4,
          bgcolor: "background.paper",
          boxShadow: "0 24px 60px -44px rgb(31 42 55 / 0.45)",
        }}
      >
        {children}
      </Paper>
    </Box>
  );
}
