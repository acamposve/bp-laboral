import { useId } from "react";

import Box from "@mui/material/Box";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";

import type { ReactNode } from "react";

/**
 * Standard white card for page sections: subtle border, soft shadow (theme tokens) and a header
 * with title, optional description and an optional right-side `actions` slot. It preserves the
 * accessible contract of the former `PanelCard`/`Section`: a `<section aria-labelledby>` with a
 * heading at the right level, so existing tests and assistive technology keep working.
 */
export function SectionCard({
  title,
  description,
  actions,
  headingId,
  headingComponent = "h2",
  children,
}: {
  title: ReactNode;
  description?: ReactNode;
  actions?: ReactNode;
  headingId?: string;
  headingComponent?: "h2" | "h3" | "h4";
  children: ReactNode;
}) {
  const generatedId = useId();
  const id = headingId ?? generatedId;
  return (
    <Box component="section" aria-labelledby={id} sx={{ mb: 2.5 }}>
      <Card>
        <CardContent>
          <Box
            sx={{
              display: "flex",
              flexWrap: "wrap",
              alignItems: "flex-start",
              justifyContent: "space-between",
              gap: 1,
              mb: description ? 1 : 2,
            }}
          >
            <Typography variant="h6" component={headingComponent} id={id}>
              {title}
            </Typography>
            {actions ? (
              <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexShrink: 0 }}>
                {actions}
              </Box>
            ) : null}
          </Box>
          {description ? (
            <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
              {description}
            </Typography>
          ) : null}
          {children}
        </CardContent>
      </Card>
    </Box>
  );
}
