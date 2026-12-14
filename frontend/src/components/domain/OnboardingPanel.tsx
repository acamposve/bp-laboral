import { Hint } from "../ui/Text";
import { Button } from "../ui/Button";
import { useState } from "react";
import { Link } from "react-router";

import { onboardCompany } from "../../api/commands";
import type { OnboardingOptions } from "../../api/workspace";
import { useMutation } from "../../hooks/useMutation";
import { Banner } from "../Status";
import { SelectField, TextField, parseIntInput } from "../forms/Fields";
import { WritePanel } from "./Mutations";

import type { ReactNode } from "react";

/**
 * F7/T1-03 onboarding form. The sector and the product/service can only be chosen from the closed
 * shared catalogs the server exposes (`getOnboardingOptions`): nothing is hard-coded here and the
 * screen never rewrites a catalog name. The company is created in a single transactional command,
 * so this form sends one request and renders the stored profile answer as-is.
 */

type FormErrors = {
  name?: string;
  sectorId?: string;
  productServiceId?: string;
};

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

function SubmitButton({ pending, children }: { pending: boolean; children: ReactNode }) {
  return (
    <Button className="button" type="submit" disabled={pending} aria-busy={pending}>
      {pending ? "Guardando…" : children}
    </Button>
  );
}

export function OnboardingPanel({ options }: { options: OnboardingOptions }) {
  const mutation = useMutation();
  const [name, setName] = useState("");
  const [sectorId, setSectorId] = useState("");
  const [productServiceId, setProductServiceId] = useState("");
  const [errors, setErrors] = useState<FormErrors>({});
  const [configured, setConfigured] = useState(false);

  /**
   * Presence only. The name rules, the catalog membership of the two ids and the "tenant already
   * has a company" rule are decided by the server, which answers a sanitized problem.
   */
  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmed = name.trim();
    const sector = parseIntInput(sectorId);
    const productService = parseIntInput(productServiceId);

    const nextErrors: FormErrors = {};
    if (trimmed.length === 0) nextErrors.name = "El nombre de la empresa es obligatorio.";
    if (sector === null) nextErrors.sectorId = "Seleccione un sector del catálogo compartido.";
    if (productService === null) {
      nextErrors.productServiceId = "Seleccione un producto o servicio del catálogo compartido.";
    }
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0 || sector === null || productService === null) return;

    const created = await mutation.run(
      () => onboardCompany({ name: trimmed, sectorId: sector, productServiceId: productService }),
      "Empresa configurada.",
    );
    if (created) {
      setConfigured(true);
      setName("");
      setSectorId("");
      setProductServiceId("");
    }
  }

  return (
    <WritePanel
      title="Alta de la empresa"
      description="La empresa se crea en un único paso transaccional. El sector y el producto o servicio provienen de los catálogos compartidos del servidor y esta pantalla nunca los escribe a mano ni los deduce."
      permission="Companies.Create"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      {configured ? (
        <Hint>
          La empresa quedó configurada.{" "}
          <Link to="/empresa">Continuar en la pantalla de la empresa</Link>.
        </Hint>
      ) : null}
      <form onSubmit={(event) => void submit(event)} noValidate>
        <TextField
          label="Nombre de la empresa"
          value={name}
          onChange={setName}
          required
          maxLength={200}
          error={errors.name}
          disabled={mutation.pending}
        />
        <SelectField
          label="Sector"
          value={sectorId}
          onChange={setSectorId}
          options={[
            { value: "", label: "Seleccione un sector" },
            ...options.sectors.map((option) => ({
              value: String(option.id),
              label: option.name,
            })),
          ]}
          required
          error={errors.sectorId}
          disabled={mutation.pending}
        />
        <SelectField
          label="Producto o servicio"
          value={productServiceId}
          onChange={setProductServiceId}
          options={[
            { value: "", label: "Seleccione un producto o servicio" },
            ...options.productServices.map((option) => ({
              value: String(option.id),
              label: option.name,
            })),
          ]}
          required
          error={errors.productServiceId}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Crear empresa</SubmitButton>
      </form>
    </WritePanel>
  );
}
