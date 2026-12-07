import { DatePipe } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClienteService } from '../../../core/services/cliente.service';
import { ClientesStore } from '../../../core/state/clientes.store';
import { SesionStore } from '../../../core/state/sesion.store';

@Component({
  selector: 'app-clientes-lista',
  imports: [RouterLink, DatePipe, ReactiveFormsModule],
  templateUrl: './clientes-lista.html',
})
export class ClientesLista implements OnInit {
  private readonly servicio = inject(ClienteService);
  protected readonly store = inject(ClientesStore);
  protected readonly sesion = inject(SesionStore);

  protected readonly busqueda = new FormControl('', {
    nonNullable: true,
    validators: [Validators.maxLength(80)],
  });

  ngOnInit(): void {
    this.busqueda.setValue(this.store.busqueda());
    this.servicio.cargar(this.store.busqueda());
  }

  buscar(): void {
    if (this.busqueda.invalid) return;
    this.servicio.cargar(this.busqueda.value);
  }

  limpiar(): void {
    this.busqueda.setValue('');
    this.servicio.cargar('');
  }

  recargar(): void {
    this.servicio.cargar(this.store.busqueda());
  }
}
