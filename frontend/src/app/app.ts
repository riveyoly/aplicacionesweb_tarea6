import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Navbar } from './layout/navbar/navbar';
import { Notificaciones } from './layout/notificaciones/notificaciones';
import { SesionStore } from './core/state/sesion.store';
import { VigilanteSesionService } from './core/services/vigilante-sesion.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Navbar, Notificaciones],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly sesion = inject(SesionStore);

  constructor() {
    // Revalida la sesión con el backend mientras la app está abierta
    inject(VigilanteSesionService).iniciar();
  }
}
