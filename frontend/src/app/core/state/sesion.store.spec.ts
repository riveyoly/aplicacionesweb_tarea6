import { TestBed } from '@angular/core/testing';
import { CLAVE_NOMBRE_USUARIO } from '../services/almacenamiento-local.service';
import { SesionStore } from './sesion.store';

describe('SesionStore', () => {
  let store: SesionStore;
  const sesion = {
    usuario: { id: 1, nombre: 'Yolanda Rivera', correo: 'yolanda.rivera@gestion.local', rol: 'Administrador' as const },
    expiraUtc: '2026-12-06T12:00:00Z',
  };

  beforeEach(() => {
    localStorage.clear();
    store = TestBed.inject(SesionStore);
  });

  afterEach(() => localStorage.clear());

  it('empieza sin saber si hay sesión', () => {
    expect(store.estado()).toBe('desconocido');
    expect(store.autenticado()).toBeFalse();
  });

  it('iniciar guarda el usuario y su nombre en localStorage', () => {
    store.iniciar(sesion);
    expect(store.autenticado()).toBeTrue();
    expect(store.esAdministrador()).toBeTrue();
    expect(store.nombreGuardado()).toBe('Yolanda Rivera');
    expect(localStorage.getItem(CLAVE_NOMBRE_USUARIO)).toBe('Yolanda Rivera');
  });

  it('validada registra la hora en que el backend confirmó la sesión', () => {
    store.validada({ valida: true, ...sesion, expiraUtc: sesion.expiraUtc, validadaUtc: '2026-12-06T11:40:00Z' });
    expect(store.ultimaValidacionUtc()).toBe('2026-12-06T11:40:00Z');
    expect(store.autenticado()).toBeTrue();
  });

  it('expirar limpia el usuario, borra el localStorage y deja el aviso', () => {
    store.iniciar(sesion);
    store.expirar();
    expect(store.autenticado()).toBeFalse();
    expect(store.usuario()).toBeNull();
    expect(store.nombreGuardado()).toBeNull();
    expect(localStorage.getItem(CLAVE_NOMBRE_USUARIO)).toBeNull();
    expect(store.aviso()).toContain('expiró');
  });
});
