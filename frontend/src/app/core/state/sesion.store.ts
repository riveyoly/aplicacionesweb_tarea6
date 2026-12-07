import { computed, inject, Injectable, signal } from '@angular/core';
import { Rol, Sesion, Usuario, ValidacionSesion } from '../models/sesion';
import { AlmacenamientoLocalService } from '../services/almacenamiento-local.service';

export type EstadoSesion = 'desconocido' | 'autenticado' | 'anonimo';

/**
 * Estado centralizado de la sesión (signals). Es la única fuente de verdad
 * sobre quién está conectado: la usan los guards, el interceptor y la vista.
 *
 * - El nombre del usuario se guarda en localStorage al iniciar sesión y se
 *   borra al cerrarla o cuando el backend dice que la sesión ya no es válida.
 * - No guarda tokens ni contraseñas: la sesión vive en la cookie HttpOnly.
 */
@Injectable({ providedIn: 'root' })
export class SesionStore {
  private readonly almacenamiento = inject(AlmacenamientoLocalService);

  private readonly _estado = signal<EstadoSesion>('desconocido');
  private readonly _usuario = signal<Usuario | null>(null);
  private readonly _expiraUtc = signal<string | null>(null);
  private readonly _ultimaValidacionUtc = signal<string | null>(null);
  private readonly _nombreGuardado = signal<string | null>(this.almacenamiento.leerNombre());
  private readonly _aviso = signal<string | null>(null);

  readonly estado = this._estado.asReadonly();
  readonly usuario = this._usuario.asReadonly();
  readonly expiraUtc = this._expiraUtc.asReadonly();
  readonly ultimaValidacionUtc = this._ultimaValidacionUtc.asReadonly();
  /** Nombre guardado en localStorage (lo que el backend debe confirmar). */
  readonly nombreGuardado = this._nombreGuardado.asReadonly();
  readonly aviso = this._aviso.asReadonly();
  readonly autenticado = computed(() => this._estado() === 'autenticado');
  readonly esAdministrador = computed(() => this._usuario()?.rol === 'Administrador');

  /** Login correcto: guarda el usuario y su nombre en localStorage. */
  iniciar(sesion: Sesion): void {
    this._usuario.set(sesion.usuario);
    this._expiraUtc.set(sesion.expiraUtc);
    this._estado.set('autenticado');
    this._aviso.set(null);
    this.guardarNombre(sesion.usuario.nombre);
  }

  /** El backend confirmó la sesión: se actualizan los datos y la hora de validación. */
  validada(validacion: ValidacionSesion): void {
    this.iniciar({ usuario: validacion.usuario, expiraUtc: validacion.expiraUtc });
    this._ultimaValidacionUtc.set(validacion.validadaUtc);
  }

  /** Limpia la sesión local y el localStorage. El aviso se muestra en el login. */
  cerrar(aviso: string | null = null): void {
    this._usuario.set(null);
    this._expiraUtc.set(null);
    this._ultimaValidacionUtc.set(null);
    this._estado.set('anonimo');
    this._aviso.set(aviso);
    this._nombreGuardado.set(null);
    this.almacenamiento.borrarNombre();
  }

  expirar(): void {
    this.cerrar('Tu sesión expiró. Inicia sesión de nuevo.');
  }

  /** Otra pestaña cambió el localStorage: se vuelve a leer. */
  releerNombreGuardado(): void {
    this._nombreGuardado.set(this.almacenamiento.leerNombre());
  }

  tieneRol(rol: Rol): boolean {
    return this._usuario()?.rol === rol;
  }

  limpiarAviso(): void {
    this._aviso.set(null);
  }

  private guardarNombre(nombre: string): void {
    this.almacenamiento.guardarNombre(nombre);
    this._nombreGuardado.set(nombre);
  }
}
