import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-no-encontrado',
  imports: [RouterLink],
  template: `
    <div class="container py-5 text-center">
      <h1 class="display-6">Página no encontrada</h1>
      <p class="text-body-secondary">La dirección que abriste no existe.</p>
      <a routerLink="/inicio" class="btn btn-primary">Ir al inicio</a>
    </div>
  `,
})
export class NoEncontrado {}
