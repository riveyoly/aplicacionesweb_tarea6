import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, retry, tap, throwError, timer } from 'rxjs';
import { Cliente, NuevoCliente } from '../models/cliente';
import { ClientesStore } from '../state/clientes.store';
import { API } from './api';

/** Seleccionar e insertar clientes (procedimientos fn_listar_clientes y sp_insertar_cliente). */
@Injectable({ providedIn: 'root' })
export class ClienteService {
  private readonly http = inject(HttpClient);
  private readonly store = inject(ClientesStore);

  /**
   * Carga la tabla. Si falla la red o el servidor (0 / 5xx) reintenta 2 veces
   * con espera creciente; los errores 4xx no se reintentan.
   */
  cargar(busqueda = ''): void {
    this.store.iniciarCarga(busqueda);
    const params = busqueda.trim() ? new HttpParams().set('buscar', busqueda.trim()) : undefined;

    this.http
      .get<Cliente[]>(API.clientes, { params })
      .pipe(
        retry({
          count: 2,
          delay: (error: HttpErrorResponse, intento) =>
            error.status === 0 || error.status >= 500 ? timer(400 * intento) : throwError(() => error),
        }),
      )
      .subscribe({
        next: (clientes) => this.store.cargados(clientes),
        error: (error: HttpErrorResponse) =>
          this.store.fallo(
            error.status === 0
              ? 'No se pudo conectar con el servidor.'
              : 'No se pudo cargar la lista de clientes.',
          ),
      });
  }

  crear(cliente: NuevoCliente): Observable<Cliente> {
    return this.http.post<Cliente>(API.clientes, cliente).pipe(tap((c) => this.store.agregado(c)));
  }
}
