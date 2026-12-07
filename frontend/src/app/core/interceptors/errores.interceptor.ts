import {
  HttpContextToken,
  HttpErrorResponse,
  HttpEventType,
  HttpInterceptorFn,
  HttpRequest,
  HttpXsrfTokenExtractor,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, filter, switchMap, take, throwError } from 'rxjs';
import { leerProblema } from '../models/problema';
import { API } from '../services/api';
import { NotificacionService } from '../services/notificacion.service';
import { ClientesStore } from '../state/clientes.store';
import { SesionStore } from '../state/sesion.store';

/** Marca una petición que ya se reintentó tras renovar el token CSRF. */
export const REINTENTO_CSRF = new HttpContextToken<boolean>(() => false);

/**
 * Manejo centralizado de errores HTTP:
 *  401 -> la sesión expiró o se cerró: limpia el estado y lleva al login.
 *  403 -> token CSRF vencido: pide uno nuevo y reintenta UNA vez.
 *         rol sin permiso: muestra el mensaje.
 *  0   -> sin conexión.   5xx -> error del servidor.
 *  400 / 409 / 429 los maneja cada formulario (errores por campo).
 */
export const erroresInterceptor: HttpInterceptorFn = (req, next) => {
  const sesion = inject(SesionStore);
  const clientes = inject(ClientesStore);
  const router = inject(Router);
  const notificaciones = inject(NotificacionService);
  const xsrf = inject(HttpXsrfTokenExtractor);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const esRutaDeAuth = [API.login, API.me, API.logout, API.validarSesion].some((r) => req.url.startsWith(r));
      const problema = leerProblema(error);
      const esCsrf = error.status === 403 && (problema.title ?? '').includes('CSRF');

      if (error.status === 401 && !esRutaDeAuth && sesion.autenticado()) {
        clientes.limpiar();
        sesion.expirar();
        router.navigate(['/login'], { queryParams: { motivo: 'expirada' } });
      } else if (esCsrf && !req.context.get(REINTENTO_CSRF)) {
        // Renueva el token CSRF y repite la petición original con el token nuevo
        return next(new HttpRequest('GET', API.csrf, { withCredentials: true })).pipe(
          filter((evento) => evento.type === HttpEventType.Response),
          take(1),
          switchMap(() =>
            next(
              req.clone({
                context: req.context.set(REINTENTO_CSRF, true),
                setHeaders: { 'X-XSRF-TOKEN': xsrf.getToken() ?? '' },
              }),
            ),
          ),
        );
      } else if (error.status === 403 && !esRutaDeAuth) {
        notificaciones.error(problema.detail ?? 'No tienes permiso para realizar esta acción.');
      } else if (error.status === 0) {
        notificaciones.error('No se pudo conectar con el servidor. Revisa tu conexión.');
      } else if (error.status >= 500) {
        notificaciones.error('Ocurrió un error en el servidor. Intenta de nuevo más tarde.');
      }

      return throwError(() => error);
    }),
  );
};
