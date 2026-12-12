import { Link, useNavigate } from "react-router";

import { useSession } from "../session/SessionContext";

/**
 * Explicit destination for a denied access. It explains the situation in Spanish and offers the two
 * safe ways out: back to the dashboard or out of the session. It does not reveal which policy, role
 * or record caused the denial.
 */
export function AccessDeniedPage() {
  const { signOut } = useSession();
  const navigate = useNavigate();

  async function leave() {
    await signOut();
    navigate("/sesion", { replace: true });
  }

  return (
    <section aria-labelledby="acceso-denegado-titulo">
      <h1 id="acceso-denegado-titulo" tabIndex={-1}>
        Acceso denegado
      </h1>
      <div className="panel">
        <p>
          Su sesión no tiene permisos para la sección solicitada. El servidor autoriza cada
          operación con las políticas del rol y del tenant activos; esta pantalla no las interpreta.
        </p>
        <p className="field-hint">
          Si necesita esa sección, pida a un administrador del tenant que revise su rol. Si cree que
          se trata de un error, cierre la sesión y vuelva a iniciarla.
        </p>
        <p>
          <Link to="/panel" className="button button-secondary">
            Volver al panel principal
          </Link>{" "}
          <button type="button" className="button" onClick={() => void leave()}>
            Cerrar sesión
          </button>
        </p>
      </div>
    </section>
  );
}
