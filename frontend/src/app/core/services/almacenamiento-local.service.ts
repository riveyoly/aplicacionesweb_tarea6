import { Injectable } from '@angular/core';

/** Clave con la que se guarda el nombre del usuario en localStorage. */
export const CLAVE_NOMBRE_USUARIO = 'gc_nombre_usuario';

/**
 * Acceso al localStorage del navegador.
 *
 * Solo se guarda el NOMBRE del usuario (para mostrarlo y para que el backend
 * lo valide). Nunca se guardan tokens ni contraseñas: la sesión real viaja
 * en la cookie HttpOnly, que JavaScript no puede leer.
 */
@Injectable({ providedIn: 'root' })
export class AlmacenamientoLocalService {
  leerNombre(): string | null {
    try {
      return localStorage.getItem(CLAVE_NOMBRE_USUARIO);
    } catch {
      return null; // navegador sin localStorage o en modo restringido
    }
  }

  guardarNombre(nombre: string): void {
    try {
      localStorage.setItem(CLAVE_NOMBRE_USUARIO, nombre);
    } catch {
      /* sin localStorage la app sigue funcionando con la cookie */
    }
  }

  borrarNombre(): void {
    try {
      localStorage.removeItem(CLAVE_NOMBRE_USUARIO);
    } catch {
      /* nada que borrar */
    }
  }

  /**
   * Avisa cuando OTRA pestaña cambia o borra el nombre (evento "storage").
   * Devuelve la función para dejar de escuchar.
   */
  escucharOtrasPestanas(alCambiar: (nombre: string | null) => void): () => void {
    const manejador = (evento: StorageEvent) => {
      if (evento.key === CLAVE_NOMBRE_USUARIO || evento.key === null) alCambiar(evento.newValue);
    };
    window.addEventListener('storage', manejador);
    return () => window.removeEventListener('storage', manejador);
  }
}
