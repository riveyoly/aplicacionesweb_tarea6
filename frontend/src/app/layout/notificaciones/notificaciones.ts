import { Component, inject } from '@angular/core';
import { NotificacionService } from '../../core/services/notificacion.service';

/** Muestra los mensajes emergentes. aria-live hace que el lector de pantalla los anuncie. */
@Component({
  selector: 'app-notificaciones',
  template: `
    <div class="toast-container position-fixed bottom-0 end-0 p-3" aria-live="polite" aria-atomic="true">
      @for (n of servicio.lista(); track n.id) {
        <div
          class="toast show align-items-center border-0 text-white"
          [class.bg-success]="n.tipo === 'exito'"
          [class.bg-danger]="n.tipo === 'error'"
          [class.bg-secondary]="n.tipo === 'info'"
          [attr.role]="n.tipo === 'error' ? 'alert' : 'status'"
        >
          <div class="d-flex">
            <div class="toast-body">{{ n.mensaje }}</div>
            <button
              type="button"
              class="btn-close btn-close-white me-2 m-auto"
              aria-label="Cerrar mensaje"
              (click)="servicio.cerrar(n.id)"
            ></button>
          </div>
        </div>
      }
    </div>
  `,
})
export class Notificaciones {
  protected readonly servicio = inject(NotificacionService);
}
