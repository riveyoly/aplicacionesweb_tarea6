import { HttpErrorResponse } from '@angular/common/http';

/** Formato ProblemDetails que devuelve la API en todos los errores. */
export interface Problema {
  status?: number;
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
  intentosRestantes?: number | null;
  segundosEspera?: number;
}

export function leerProblema(error: unknown): Problema {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    return error.error as Problema;
  }
  return {};
}

/** Busca los errores de un campo sin importar mayúsculas (Correo / correo). */
export function erroresDeCampo(problema: Problema, campo: string): string[] {
  const clave = Object.keys(problema.errors ?? {}).find(
    (k) => k.toLowerCase().replace('$.', '') === campo.toLowerCase(),
  );
  return clave ? problema.errors![clave] : [];
}
