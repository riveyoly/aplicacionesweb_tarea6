import { computed, Injectable, signal } from '@angular/core';
import { Cliente } from '../models/cliente';

/** Estado centralizado del listado de clientes (signals). */
@Injectable({ providedIn: 'root' })
export class ClientesStore {
  private readonly _clientes = signal<Cliente[]>([]);
  private readonly _cargando = signal(false);
  private readonly _error = signal<string | null>(null);
  private readonly _busqueda = signal('');

  readonly clientes = this._clientes.asReadonly();
  readonly cargando = this._cargando.asReadonly();
  readonly error = this._error.asReadonly();
  readonly busqueda = this._busqueda.asReadonly();
  readonly total = computed(() => this._clientes().length);
  readonly vacio = computed(() => !this._cargando() && !this._error() && this._clientes().length === 0);

  iniciarCarga(busqueda: string): void {
    this._busqueda.set(busqueda);
    this._cargando.set(true);
    this._error.set(null);
  }

  cargados(clientes: Cliente[]): void {
    this._clientes.set(clientes);
    this._cargando.set(false);
  }

  fallo(mensaje: string): void {
    this._error.set(mensaje);
    this._cargando.set(false);
  }

  agregado(cliente: Cliente): void {
    this._clientes.update((lista) => [cliente, ...lista.filter((c) => c.id !== cliente.id)]);
  }

  limpiar(): void {
    this._clientes.set([]);
    this._error.set(null);
    this._busqueda.set('');
  }
}
