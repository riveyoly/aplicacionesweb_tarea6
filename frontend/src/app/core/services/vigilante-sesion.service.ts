import { DestroyRef, effect, inject, Injectable, Injector } from '@angular/core';
import { Router } from '@angular/router';
import { SesionStore } from '../state/sesion.store';
import { AlmacenamientoLocalService } from './almacenamiento-local.service';
import { AuthService } from './auth.service';

/** Cada cuánto se vuelve a validar la sesión con el backend mientras la app está abierta. */
export const INTERVALO_VALIDACION_MS = 60_000;

/**
 * Mantiene la sesión validada desde el backend mientras hay alguien conectado:
 *  - cada minuto,
 *  - al volver a la pestaña (visibilitychange),
 *  - cuando otra pestaña cierra la sesión o cambia el nombre del localStorage.
 * Si el backend dice que la sesión ya no es válida, lleva al login.
 */
@Injectable({ providedIn: 'root' })
export class VigilanteSesionService {
  private readonly sesion = inject(SesionStore);
  private readonly auth = inject(AuthService);
  private readonly almacenamiento = inject(AlmacenamientoLocalService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);

  private intervalo: ReturnType<typeof setInterval> | null = null;
  private iniciado = false;

  iniciar(): void {
    if (this.iniciado) return;
    this.iniciado = true;

    // Validación periódica solo mientras hay sesión
    effect(
      () => {
        if (this.sesion.autenticado()) this.programar();
        else this.detener();
      },
      { injector: this.injector },
    );

    const alVolver = () => {
      if (document.visibilityState === 'visible' && this.sesion.autenticado()) this.validar();
    };
    document.addEventListener('visibilitychange', alVolver);

    const dejarDeEscuchar = this.almacenamiento.escucharOtrasPestanas((nombre) => {
      this.sesion.releerNombreGuardado();
      if (!this.sesion.autenticado()) return;
      if (nombre === null) {
        // Se cerró la sesión en otra pestaña
        this.sesion.cerrar('Se cerró la sesión en otra pestaña.');
        this.router.navigate(['/login'], { replaceUrl: true });
      } else {
        this.validar();
      }
    });

    this.destroyRef.onDestroy(() => {
      this.detener();
      document.removeEventListener('visibilitychange', alVolver);
      dejarDeEscuchar();
    });
  }

  /**
   * Valida con el backend como verificación PASIVA (no extiende la sesión);
   * si la sesión ya no sirve, vuelve al login.
   */
  validar(): void {
    this.auth.verificarSesion(true).subscribe((valida) => {
      if (!valida) this.router.navigate(['/login'], { replaceUrl: true });
    });
  }

  private programar(): void {
    if (this.intervalo) return;
    this.intervalo = setInterval(() => this.validar(), INTERVALO_VALIDACION_MS);
  }

  private detener(): void {
    if (this.intervalo) clearInterval(this.intervalo);
    this.intervalo = null;
  }
}
