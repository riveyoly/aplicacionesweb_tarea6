import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SesionStore } from '../state/sesion.store';
import { CLAVE_NOMBRE_USUARIO } from './almacenamiento-local.service';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let servicio: AuthService;
  let backend: HttpTestingController;
  let store: SesionStore;
  const usuario = { id: 1, nombre: 'Yolanda Rivera', correo: 'yolanda.rivera@gestion.local', rol: 'Administrador' as const };
  const sesion = { usuario, expiraUtc: '2026-12-06T12:00:00Z' };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    servicio = TestBed.inject(AuthService);
    backend = TestBed.inject(HttpTestingController);
    store = TestBed.inject(SesionStore);
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
  });

  it('login guarda la sesión y el nombre en localStorage', () => {
    servicio.login({ correo: usuario.correo, contrasena: 'x' }).subscribe();
    const req = backend.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush(sesion);

    expect(store.autenticado()).toBeTrue();
    expect(localStorage.getItem(CLAVE_NOMBRE_USUARIO)).toBe('Yolanda Rivera');
  });

  it('verificarSesion envía al backend el nombre guardado en localStorage', () => {
    store.iniciar(sesion);
    let valida: boolean | undefined;
    servicio.verificarSesion().subscribe((v) => (valida = v));

    const req = backend.expectOne('/api/auth/validar-sesion');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ nombreUsuario: 'Yolanda Rivera' });
    req.flush({ valida: true, usuario, expiraUtc: sesion.expiraUtc, validadaUtc: '2026-12-06T11:40:00Z' });

    expect(valida).toBeTrue();
    expect(store.ultimaValidacionUtc()).toBe('2026-12-06T11:40:00Z');
  });

  it('la verificación automática se envía como pasiva (no extiende la sesión)', () => {
    store.iniciar(sesion);
    servicio.verificarSesion(true).subscribe();
    const req = backend.expectOne('/api/auth/validar-sesion');
    expect(req.request.headers.get('X-Validacion-Pasiva')).toBe('1');
    req.flush({ valida: true, usuario, expiraUtc: sesion.expiraUtc, validadaUtc: '2026-12-06T11:40:00Z' });
  });

  it('si el backend responde 403 (nombre alterado) borra el localStorage y avisa', () => {
    localStorage.setItem(CLAVE_NOMBRE_USUARIO, 'Otra Persona');
    store.releerNombreGuardado();
    let valida: boolean | undefined;
    servicio.verificarSesion().subscribe((v) => (valida = v));
    backend
      .expectOne('/api/auth/validar-sesion')
      .flush({ title: 'La sesión no corresponde al usuario guardado' }, { status: 403, statusText: 'Forbidden' });

    expect(valida).toBeFalse();
    expect(localStorage.getItem(CLAVE_NOMBRE_USUARIO)).toBeNull();
    expect(store.aviso()).toContain('no eran válidos');
  });

  it('si el backend responde 401 marca la sesión como expirada', () => {
    store.iniciar(sesion);
    servicio.verificarSesion().subscribe();
    backend.expectOne('/api/auth/validar-sesion').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(store.autenticado()).toBeFalse();
    expect(store.aviso()).toContain('expiró');
  });

  it('logout limpia el estado y el localStorage aunque el servidor responda 401', () => {
    store.iniciar(sesion);
    servicio.logout().subscribe();
    backend.expectOne('/api/auth/logout').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(store.autenticado()).toBeFalse();
    expect(localStorage.getItem(CLAVE_NOMBRE_USUARIO)).toBeNull();
    expect(store.aviso()).toContain('Cerraste sesión');
  });
});
