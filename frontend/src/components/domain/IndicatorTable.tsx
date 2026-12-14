import { Hint } from "../ui/Text";
import { PanelCard } from "../ui/PanelCard";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import type { IndicatorItem, IndicatorView } from "../../api/indicators";

function displayValue(item: IndicatorItem): string {
  if (item.value === null) return "n/d";
  return `${item.value} ${item.unit}`;
}

/**
 * T3-10 read-only indicator table. The server supplies every value, label, unit, definition,
 * null reason and rounding rule; the browser only formats the invariant decimal strings for display.
 */
export function IndicatorTable({ view }: { view: IndicatorView }) {
  return (
    <PanelCard title="Indicadores del periodo">
      <Hint>
        Moneda local {view.currency}; fecha de corte {view.asOfDate}. La divisa mensual se excluye y
        no se convierte.
      </Hint>
      <TableContainer sx={{ mb: 2 }}>
        <Table size="small">
          <caption>Catálogo aprobado de indicadores por cargo, calculado en servidor.</caption>
          <TableHead>
            <TableRow>
              <TableCell component="th" scope="col">
                Indicador
              </TableCell>
              <TableCell component="th" scope="col">
                Valor
              </TableCell>
              <TableCell component="th" scope="col">
                Unidad
              </TableCell>
              <TableCell component="th" scope="col">
                Regla
              </TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {view.items.map((item) => (
              <TableRow key={item.code}>
                <TableCell component="th" scope="row">
                  {item.label}
                </TableCell>
                <TableCell>{displayValue(item)}</TableCell>
                <TableCell>{item.unit}</TableCell>
                <TableCell>{item.rounding}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      <Hint component="ul" sx={{ pl: 2.5, m: 0 }}>
        {view.notes.map((note) => (
          <li key={note}>{note}</li>
        ))}
      </Hint>
    </PanelCard>
  );
}
