import { api } from "./client";
import { ApiError } from "./session";

/**
 * T3-15: CSV downloads are POST actions (antiforgery + read policy), so there is no guessable
 * anonymous URL. The typed OpenAPI client parses the response as a blob; the browser triggers the
 * actual download locally.
 */
export async function downloadResultsCsv(periodId: number): Promise<void> {
  const { data, response } = await api.POST("/api/v1/exports/results/{periodId}", {
    params: { path: { periodId } },
    parseAs: "blob",
  });
  handleDownload(data, response, `resultados-${periodId}.csv`);
}

export async function downloadPayrollCsv(periodId: number): Promise<void> {
  const { data, response } = await api.POST("/api/v1/exports/payroll/{periodId}", {
    params: { path: { periodId } },
    parseAs: "blob",
  });
  handleDownload(data, response, `nomina-${periodId}.csv`);
}

function handleDownload(
  data: Blob | undefined,
  response: Response,
  fallbackFileName: string,
): void {
  if (!response.ok || data === undefined) {
    throw new ApiError(response.status, messageForStatus(response.status));
  }

  const fileName = fileNameFrom(response.headers.get("Content-Disposition")) ?? fallbackFileName;
  triggerDownload(data, fileName);
}

function messageForStatus(status: number): string {
  if (status === 401) return "La sesión no está iniciada o expiró.";
  if (status === 403) return "No tiene permisos para exportar este contenido.";
  if (status === 404) return "El periodo no está disponible para exportación.";
  if (status === 503) return "La exportación no está disponible en este entorno.";
  return "No se pudo generar la exportación.";
}

function fileNameFrom(disposition: string | null): string | null {
  if (!disposition) return null;
  const match = /filename="?([^";]+)"?/i.exec(disposition);
  return match?.[1] ?? null;
}

function triggerDownload(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.rel = "noopener";
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}
