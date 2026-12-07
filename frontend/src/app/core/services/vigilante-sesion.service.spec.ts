import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { SesionStore } from '../state/sesion.store';
import { CLAVE_NOMBRE_USUARIO } from './almacenamiento-local.service';
import { AuthService } from './auth.service';
import { VigilanteSesionService } from './vigilante-sesion.service';

describe('VigilanteSesionService', () => {
  let store: SesionStore;
  let router: Router;
  let auth: jasmine.SpyObj<AuthService>;
  const sesion = {
    usuario: { id: 1, nombre: 'Yolanda Rivera', correo: 'y@gestion.local', rol: 'Administrador' as const },
    expiraUtc: null,
  };

  beforeEach(() => {
    localStorage.clear();
    auth = jasmine.createSpyObj<AuthService>('AuthService', ['verificarSesion']);
    auth.verificarSesion.and.returnValue(of(true));
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: AuthService, useValue: auth }] });
    store = TestBed.inject(SesionStore);
    router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.resolveTo(true);
    TestBed.inject(VigilanteSesionService).iniciar();
    store.iniciar(sesion);
  });

  afterEach(() => localStorage.clear());

  it('si otra pestaña cierra la sesión, esta también vuelve al login', () => {
    localStorage.removeItem(CLAVE_NOMBRE_USUARIO);
    window.dispatchEvent(new StorageEvent('storage', { key: CLAVE_NOMBRE_USUARIO, newValue: null }));

    expect(store.autenticado()).toBeFalse();
    expect(store.aviso()).toContain('otra pestaña');
    expect(router.navigate).toHaveBeenCalledWith(['/login'], { replaceUrl: true });
  });

  it('si otra pestaña cambia el nombre guardado, valida con el backend', () => {
    window.dispatchEvent(new StorageEvent('storage', { key: CLAVE_NOMBRE_USUARIO, newValue: 'Otra Persona' }));
    expect(auth.verificarSesion).toHaveBeenCalledWith(true);
  });
});
