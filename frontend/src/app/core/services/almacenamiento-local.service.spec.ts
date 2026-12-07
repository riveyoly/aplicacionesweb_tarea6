import { TestBed } from '@angular/core/testing';
import { AlmacenamientoLocalService, CLAVE_NOMBRE_USUARIO } from './almacenamiento-local.service';

describe('AlmacenamientoLocalService', () => {
  let servicio: AlmacenamientoLocalService;

  beforeEach(() => {
    localStorage.clear();
    servicio = TestBed.inject(AlmacenamientoLocalService);
  });

  afterEach(() => localStorage.clear());

  it('guarda, lee y borra el nombre del usuario en localStorage', () => {
    servicio.guardarNombre('Yolanda Rivera');
    expect(localStorage.getItem(CLAVE_NOMBRE_USUARIO)).toBe('Yolanda Rivera');
    expect(servicio.leerNombre()).toBe('Yolanda Rivera');

    servicio.borrarNombre();
    expect(servicio.leerNombre()).toBeNull();
  });

  it('avisa cuando otra pestaña borra el nombre', () => {
    const cambios: (string | null)[] = [];
    const dejar = servicio.escucharOtrasPestanas((n) => cambios.push(n));

    window.dispatchEvent(new StorageEvent('storage', { key: CLAVE_NOMBRE_USUARIO, newValue: null }));
    window.dispatchEvent(new StorageEvent('storage', { key: 'otra-clave', newValue: 'x' }));
    dejar();
    window.dispatchEvent(new StorageEvent('storage', { key: CLAVE_NOMBRE_USUARIO, newValue: 'y' }));

    expect(cambios).toEqual([null]);
  });
});
