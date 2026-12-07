import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, finalize, map, Observable, of, switchMap, tap } from 'rxjs';
import { Credenciales, Sesion, ValidacionSesion } from '../models/sesion';
import { SesionStore } from '../state/sesion.store';
import { ClientesStore } from '../state/clientes.store';
import { API } from './api';

/** Inicio de sesión, cierre y validación de la sesión contra el backend. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sesion = inject(SesionStore);
  private readonly clientes = inject(ClientesStore);

  /** Pide el token CSRF (la API lo deja en la cookie XSRF-TOKEN). */
  obtenerCsrf(): Observable<void> {
    return this.http.get(API.csrf).pipe(map(() => undefined));
  }

  /** Login: el SesionStore guarda el nombre del usuario en localStorage. */
  login(credenciales: Credenciales): Observable<Sesion> {
    return this.http.post<Sesion>(API.login, credenciales).pipe(tap((s) => this.sesion.iniciar(s)));
  }

  /** Cierra la sesión en el servidor; pase lo que pase, limpia el estado y el localStorage. */
  logout(): Observable<void> {
    return this.http.post(API.logout, null).pipe(
      map(() => undefined),
      catchError(() => of(undefined)),
      finalize(() => {
        this.clientes.limpiar();
        this.sesion.cerrar('Cerraste sesión correctamente.');
      }),
    );
  }

  /**
   * Valida la sesión DESDE EL BACKEND (POST /api/auth/validar-sesion).
   * Envía el nombre guardado en localStorage; el servidor revisa que la sesión
   * de la cookie siga vigente en la base de datos y que el nombre le pertenezca.
   *   200 -> sesión válida (se actualiza el estado y el localStorage)
   *   401 -> sesión vencida o cerrada
   *   403 -> el nombre del localStorage no corresponde (el servidor cierra la sesión)
   *
   * pasiva = true: verificación automática de la app (temporizador, volver a la
   * pestaña). El backend valida pero NO extiende la sesión, así una pestaña
   * abierta sin uso igual expira por inactividad.
   */
  verificarSesion(pasiva = false): Observable<boolean> {
    const nombreUsuario = this.sesion.nombreGuardado();
    const headers = pasiva ? new HttpHeaders({ 'X-Validacion-Pasiva': '1' }) : undefined;
    return this.http.post<ValidacionSesion>(API.validarSesion, { nombreUsuario }, { headers }).pipe(
      tap((validacion) => this.sesion.validada(validacion)),
      map(() => true),
      catchError((error: HttpErrorResponse) => {
        const habiaSesion = this.sesion.autenticado() || !!nombreUsuario;
        this.clientes.limpiar();
        if (error.status === 403 && !this.esErrorCsrf(error)) {
          this.sesion.cerrar(
            'Los datos de sesión guardados en este navegador no eran válidos. Inicia sesión de nuevo.',
          );
        } else if (habiaSesion && error.status === 401) {
          this.sesion.expirar();
        } else {
          this.sesion.cerrar(this.sesion.aviso());
        }
        return of(false);
      }),
    );
  }

  /** Al arrancar la app: token CSRF y validación de la sesión con el backend. */
  inicializar(): Observable<boolean> {
    return this.obtenerCsrf().pipe(
      catchError(() => of(undefined)),
      switchMap(() => this.verificarSesion()),
    );
  }

  private esErrorCsrf(error: HttpErrorResponse): boolean {
    return String(error.error?.title ?? '').includes('CSRF');
  }
}
