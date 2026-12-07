import { Component, computed, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { erroresDeCampo, leerProblema } from '../../core/models/problema';
import { AuthService } from '../../core/services/auth.service';
import { SesionStore } from '../../core/state/sesion.store';
import { mensajeError, Validadores } from '../../core/validators/validadores';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly sesion = inject(SesionStore);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  /** Parámetros de la URL (?volver=/clientes&motivo=expirada) */
  readonly volver = input<string>();
  readonly motivo = input<string>();

  protected readonly formulario = inject(FormBuilder).nonNullable.group({
    correo: ['', [Validators.required, Validators.maxLength(120), Validadores.correo]],
    contrasena: ['', [Validators.required, Validators.maxLength(100)]],
  });

  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly detalleError = signal<string | null>(null);
  protected readonly segundosBloqueo = signal(0);
  protected readonly verContrasena = signal(false);
  protected readonly aviso = signal<string | null>(null);
  protected readonly bloqueado = computed(() => this.segundosBloqueo() > 0);

  protected readonly mensajeError = mensajeError;

  ngOnInit(): void {
    // Aviso de sesión expirada o cerrada (viene del estado centralizado)
    this.aviso.set(
      this.sesion.aviso() ??
        (this.motivo() === 'expirada' ? 'Tu sesión expiró. Inicia sesión de nuevo.' : null),
    );
    this.sesion.limpiarAviso();
  }

  protected campoInvalido(nombre: 'correo' | 'contrasena'): boolean {
    const control = this.formulario.controls[nombre];
    return control.invalid && (control.touched || control.dirty);
  }

  iniciarSesion(): void {
    if (this.formulario.invalid || this.enviando() || this.bloqueado()) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.enviando.set(true);
    this.error.set(null);
    this.detalleError.set(null);
    this.aviso.set(null);

    this.auth
      .login(this.formulario.getRawValue())
      .pipe(finalize(() => this.enviando.set(false)))
      .subscribe({
        next: () => {
          const volver = this.volver();
          const destino = volver && volver.startsWith('/') && !volver.startsWith('//') ? volver : '/inicio';
          this.router.navigateByUrl(destino, { replaceUrl: true });
        },
        error: (e: HttpErrorResponse) => this.mostrarError(e),
      });
  }

  private mostrarError(e: HttpErrorResponse): void {
    const problema = leerProblema(e);
    switch (e.status) {
      case 401:
        this.error.set(problema.title ?? 'Correo o contraseña incorrectos');
        this.detalleError.set(problema.detail ?? null);
        this.formulario.controls.contrasena.reset();
        break;
      case 429:
        this.error.set(problema.title ?? 'Cuenta bloqueada temporalmente');
        this.iniciarCuentaRegresiva(
          problema.segundosEspera ?? Number(e.headers?.get('Retry-After') ?? 60),
        );
        break;
      case 400:
        this.error.set('Revisa los datos ingresados.');
        for (const campo of ['correo', 'contrasena'] as const) {
          const errores = erroresDeCampo(problema, campo);
          if (errores.length) this.formulario.controls[campo].setErrors({ servidor: errores[0] });
        }
        break;
      case 403:
        this.error.set('La página estuvo abierta mucho tiempo. Recárgala e intenta de nuevo.');
        break;
      case 0:
        this.error.set('No se pudo conectar con el servidor.');
        break;
      default:
        this.error.set('Ocurrió un error inesperado. Intenta de nuevo.');
    }
  }

  private iniciarCuentaRegresiva(segundos: number): void {
    this.segundosBloqueo.set(Math.max(1, Math.ceil(segundos)));
    const intervalo = setInterval(() => {
      this.segundosBloqueo.update((s) => s - 1);
      if (this.segundosBloqueo() <= 0) {
        clearInterval(intervalo);
        this.error.set(null);
        this.detalleError.set(null);
      }
    }, 1000);
    this.destroyRef.onDestroy(() => clearInterval(intervalo));
  }

  protected formatoTiempo(segundos: number): string {
    const m = Math.floor(segundos / 60);
    const s = segundos % 60;
    return `${m}:${s.toString().padStart(2, '0')}`;
  }
}
