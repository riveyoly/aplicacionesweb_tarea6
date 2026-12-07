import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { Rol } from '../models/sesion';
import { AuthService } from '../services/auth.service';
import { NotificacionService } from '../services/notificacion.service';
import { SesionStore } from '../state/sesion.store';

/**
 * Rutas protegidas: exige sesión. Si el estado local dice que hay sesión,
 * la confirma con el servidor (GET /api/auth/me) por si expiró.
 */
export const authGuard: CanActivateFn = (_ruta, estado) => {
  const sesion = inject(SesionStore);
  const auth = inject(AuthService);
  const router = inject(Router);
  const alLogin = () =>
    router.createUrlTree(['/login'], { queryParams: { volver: estado.url } });

  if (!sesion.autenticado()) return alLogin();
  return auth.verificarSesion().pipe(map((valida) => (valida ? true : alLogin())));
};

/** La pantalla de login solo para quien NO ha iniciado sesión. */
export const invitadoGuard: CanActivateFn = () => {
  const sesion = inject(SesionStore);
  return sesion.autenticado() ? inject(Router).createUrlTree(['/inicio']) : true;
};

/** Exige el rol indicado en data.rol de la ruta (por ejemplo, Administrador). */
export const rolGuard: CanActivateFn = (ruta) => {
  const sesion = inject(SesionStore);
  const rol = ruta.data['rol'] as Rol;
  if (sesion.tieneRol(rol)) return true;

  inject(NotificacionService).error(`Esta opción es solo para el rol ${rol}.`);
  return inject(Router).createUrlTree(['/clientes']);
};
