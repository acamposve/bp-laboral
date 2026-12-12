import { Link } from "react-router";

/**
 * Static privacy note. It describes only what the application actually does with the data it
 * handles: no inventory of personal data, no retention period and no legal claim is invented.
 */
export function PrivacyPage() {
  return (
    <section aria-labelledby="privacidad-titulo">
      <h1 id="privacidad-titulo" tabIndex={-1}>
        Privacidad y tratamiento de datos
      </h1>
      <div className="panel">
        <h2 className="panel-title">Datos que trata la aplicación</h2>
        <p>
          BPlaboral es un entorno de trabajo para la gestión de compensación y estructura de cargos.
          La aplicación trata únicamente los datos que usted escribe en sus formularios y los que el
          servidor le devuelve: cuenta, empresa, cargos, valoraciones, nómina, beneficios y
          desempeño del tenant activo.
        </p>
        <h2 className="panel-title">Datos sintéticos en pruebas</h2>
        <p>
          Las pruebas, demostraciones y entornos de referencia usan datos sintéticos. No se utilizan
          datos productivos reales en las pruebas, y los ejemplos de correo terminan en{" "}
          <code>@example.invalid</code> para que no puedan corresponder a una persona real.
        </p>
        <h2 className="panel-title">Sesión y cookies</h2>
        <p>
          La sesión se guarda en una cookie HttpOnly que el navegador no puede leer desde el código
          de la página. El token antifalsificación se mantiene solo en memoria y se envía en la
          cabecera <code>X-CSRF-TOKEN</code> en las operaciones de escritura. No se usan cookies de
          publicidad ni de seguimiento.
        </p>
        <h2 className="panel-title">Sus datos de cuenta</h2>
        <p>
          Puede consultar el correo, el rol y el estado de su cuenta, y cambiar su correo o su
          contraseña desde <Link to="/cuenta">Mi cuenta</Link>. Cada cambio exige la contraseña
          actual y lo valida el servidor.
        </p>
      </div>
    </section>
  );
}
