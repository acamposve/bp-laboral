import { useId } from "react";

import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";
import type { SxProps, Theme } from "@mui/material/styles";

import type { ReactNode } from "react";

/**
 * Soft pastel surface used by panels across the SPA. It keeps the old accessible contract
 * (`<section aria-labelledby>`, a heading at the right level) while rendering a MUI Card.
 */
export function PanelCard({
  title,
  description,
  headingId,
  headingComponent = "h2",
  titleVariant = "h6",
  children,
  sx,
}: {
  title: ReactNode;
  description?: ReactNode;
  headingId?: string;
  headingComponent?: "h2" | "h3" | "h4";
  titleVariant?: "h5" | "h6" | "subtitle1";
  children: ReactNode;
  sx?: SxProps<Theme>;
}) {
  const generatedId = useId();
  const id = headingId ?? generatedId;
  return (
    <Card
      component="section"
      aria-labelledby={id}
      sx={[{ mb: 2.5 }, ...(Array.isArray(sx) ? sx : [sx])]}
    >
      <CardContent>
        <Typography variant={titleVariant} component={headingComponent} id={id} sx={{ mb: 1 }}>
          {title}
        </Typography>
        {description ? (
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            {description}
          </Typography>
        ) : null}
        {children}
      </CardContent>
    </Card>
  );
}
