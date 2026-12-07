import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { CLAVE_NOMBRE_USUARIO } from '../../core/services/almacenamiento-local.service';
import { NotificacionService } from '../../core/services/notificacion.service';
import { SesionStore } from '../../core/state/sesion.store';

@Component({
  selector: 'app-inicio',
  imports: [RouterLink, DatePipe],
  templateUrl: './inicio.html',
  styleUrl: './inicio.css',
})
export class Inicio {
  protected readonly sesion = inject(SesionStore);
  private readonly auth = inject(AuthService);
  private readonly notificaciones = inject(NotificacionService);
  private readonly router = inject(Router);

  protected readonly claveLocalStorage = CLAVE_NOMBRE_USUARIO;
  protected readonly validando = signal(false);

  /** Pide al backend que valide la sesión en este momento. */
  validarAhora(): void {
    this.validando.set(true);
    this.auth
      .verificarSesion()
      .pipe(finalize(() => this.validando.set(false)))
      .subscribe((valida) => {
        if (valida) this.notificaciones.exito('El servidor confirmó que tu sesión es válida.');
        else this.router.navigate(['/login'], { replaceUrl: true });
      });
  }
}
