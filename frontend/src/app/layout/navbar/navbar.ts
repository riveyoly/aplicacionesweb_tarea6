import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { SesionStore } from '../../core/state/sesion.store';

@Component({
  selector: 'app-navbar',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './navbar.html',
  styleUrl: './navbar.css',
})
export class Navbar {
  protected readonly sesion = inject(SesionStore);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly menuAbierto = signal(false);
  protected readonly cerrando = signal(false);

  cerrarSesion(): void {
    this.cerrando.set(true);
    this.auth.logout().subscribe({
      complete: () => {
        this.cerrando.set(false);
        // replaceUrl: el botón "Atrás" no regresa a una página protegida
        this.router.navigate(['/login'], { replaceUrl: true });
      },
    });
  }
}
