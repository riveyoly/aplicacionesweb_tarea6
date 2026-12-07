import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { Observable, of } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { SesionStore } from '../state/sesion.store';
import { authGuard, invitadoGuard, rolGuard } from './auth.guards';

describe('Guards de ruta', () => {
  let store: SesionStore;
  let auth: jasmine.SpyObj<AuthService>;
  const estado = { url: '/clientes' } as RouterStateSnapshot;
  const ejecutar = (guard: typeof authGuard, ruta = {} as ActivatedRouteSnapshot) =>
    TestBed.runInInjectionContext(() => guard(ruta, estado));

  beforeEach(() => {
    auth = jasmine.createSpyObj<AuthService>('AuthService', ['verificarSesion']);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    });
    store = TestBed.inject(SesionStore);
  });

  it('authGuard sin sesión redirige a /login con la ruta de regreso', () => {
    const resultado = ejecutar(authGuard) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(resultado)).toBe('/login?volver=%2Fclientes');
    expect(auth.verificarSesion).not.toHaveBeenCalled();
  });

  it('authGuard con sesión la confirma con el servidor', (done) => {
    store.iniciar({ usuario: { id: 1, nombre: 'Y', correo: 'y@g.local', rol: 'Consulta' }, expiraUtc: null });
    auth.verificarSesion.and.returnValue(of(true));
    (ejecutar(authGuard) as Observable<boolean>).subscribe((r) => {
      expect(r).toBeTrue();
      done();
    });
  });

  it('invitadoGuard manda al inicio si ya hay sesión', () => {
    store.iniciar({ usuario: { id: 1, nombre: 'Y', correo: 'y@g.local', rol: 'Consulta' }, expiraUtc: null });
    const resultado = ejecutar(invitadoGuard) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(resultado)).toBe('/inicio');
  });

  it('rolGuard bloquea al rol Consulta en rutas de Administrador', () => {
    store.iniciar({ usuario: { id: 2, nombre: 'C', correo: 'c@g.local', rol: 'Consulta' }, expiraUtc: null });
    const ruta = { data: { rol: 'Administrador' } } as unknown as ActivatedRouteSnapshot;
    const resultado = ejecutar(rolGuard, ruta) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(resultado)).toBe('/clientes');
  });
});
