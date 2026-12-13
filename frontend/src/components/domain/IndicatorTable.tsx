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
    <section className="panel stack-top" aria-labelledby="indicadores-titulo">
      <h2 id="indicadores-titulo" className="panel-title">
        Indicadores del periodo
      </h2>
      <p className="field-hint">
        Moneda local {view.currency}; fecha de corte {view.asOfDate}. La divisa mensual se excluye y
        no se convierte.
      </p>
      <table className="data-table">
        <caption>Catálogo aprobado de indicadores por cargo, calculado en servidor.</caption>
        <thead>
          <tr>
            <th scope="col">Indicador</th>
            <th scope="col">Valor</th>
            <th scope="col">Unidad</th>
            <th scope="col">Regla</th>
          </tr>
        </thead>
        <tbody>
          {view.items.map((item) => (
            <tr key={item.code}>
              <th scope="row">{item.label}</th>
              <td>{displayValue(item)}</td>
              <td>{item.unit}</td>
              <td>{item.rounding}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <ul className="field-hint">
        {view.notes.map((note) => (
          <li key={note}>{note}</li>
        ))}
      </ul>
    </section>
  );
}
