import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { NotificacionService } from '../services/notificacion.service';
import { SesionStore } from '../state/sesion.store';
import { credencialesInterceptor } from './credenciales.interceptor';
import { erroresInterceptor } from './errores.interceptor';

describe('Interceptores HTTP', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let store: SesionStore;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([credencialesInterceptor, erroresInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    store = TestBed.inject(SesionStore);
    router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.resolveTo(true);
    store.iniciar({ usuario: { id: 1, nombre: 'Y', correo: 'y@g.local', rol: 'Administrador' }, expiraUtc: null });
  });

  afterEach(() => backend.verify());

  it('envía las peticiones a la API con withCredentials', () => {
    http.get('/api/clientes').subscribe();
    const req = backend.expectOne('/api/clientes');
    expect(req.request.withCredentials).toBeTrue();
    req.flush([]);
  });

  it('401 en una ruta protegida: expira la sesión y lleva al login', () => {
    http.get('/api/clientes').subscribe({ error: () => undefined });
    backend.expectOne('/api/clientes').flush({ title: 'Sesión no válida o expirada' }, { status: 401, statusText: 'Unauthorized' });

    expect(store.autenticado()).toBeFalse();
    expect(store.aviso()).toContain('expiró');
    expect(router.navigate).toHaveBeenCalledWith(['/login'], { queryParams: { motivo: 'expirada' } });
  });

  it('403 por token CSRF: pide uno nuevo y reintenta una vez', () => {
    let respuesta: unknown;
    http.post('/api/clientes', {}).subscribe((r) => (respuesta = r));

    backend.expectOne('/api/clientes').flush({ title: 'Token CSRF inválido o ausente' }, { status: 403, statusText: 'Forbidden' });
    backend.expectOne('/api/auth/csrf').flush({});
    backend.expectOne('/api/clientes').flush({ id: 7 }, { status: 201, statusText: 'Created' });

    expect(respuesta).toEqual({ id: 7 });
  });

  it('403 por rol: muestra el mensaje y no reintenta', () => {
    const notificaciones = TestBed.inject(NotificacionService);
    http.post('/api/clientes', {}).subscribe({ error: () => undefined });
    backend
      .expectOne('/api/clientes')
      .flush({ title: 'Acceso denegado', detail: 'Su rol no tiene permiso para esta acción.' }, { status: 403, statusText: 'Forbidden' });

    expect(notificaciones.lista()[0].mensaje).toBe('Su rol no tiene permiso para esta acción.');
  });
});
