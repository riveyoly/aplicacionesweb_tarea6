import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { NuevoCliente } from '../../../core/models/cliente';
import { erroresDeCampo, leerProblema } from '../../../core/models/problema';
import { ClienteService } from '../../../core/services/cliente.service';
import { NotificacionService } from '../../../core/services/notificacion.service';
import { mensajeError, Validadores } from '../../../core/validators/validadores';

type Campo = keyof NuevoCliente;

interface DefinicionCampo {
  nombre: Campo;
  etiqueta: string;
  tipo: string;
  ayuda: string;
  autocompletar: string;
  max: number;
}

@Component({
  selector: 'app-cliente-nuevo',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './cliente-nuevo.html',
})
export class ClienteNuevo {
  private readonly servicio = inject(ClienteService);
  private readonly notificaciones = inject(NotificacionService);
  private readonly router = inject(Router);
  private readonly resumen = viewChild<ElementRef<HTMLElement>>('resumen');

  protected readonly formulario = inject(FormBuilder).nonNullable.group({
    nombres: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80), Validadores.soloLetras]],
    apellidos: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80), Validadores.soloLetras]],
    cedula: ['', [Validators.required, Validadores.cedula]],
    correo: ['', [Validators.required, Validators.maxLength(120), Validadores.correo]],
    telefono: ['', [Validators.required, Validadores.telefono]],
    direccion: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(200)]],
  });

  /** Campos en el orden del formulario, con su etiqueta y ayuda. */
  protected readonly campos: DefinicionCampo[] = [
    { nombre: 'nombres', etiqueta: 'Nombres', tipo: 'text', ayuda: 'Solo letras y espacios.', autocompletar: 'given-name', max: 80 },
    { nombre: 'apellidos', etiqueta: 'Apellidos', tipo: 'text', ayuda: 'Solo letras y espacios.', autocompletar: 'family-name', max: 80 },
    { nombre: 'cedula', etiqueta: 'Cédula', tipo: 'text', ayuda: '10 dígitos, cédula ecuatoriana válida.', autocompletar: 'off', max: 10 },
    { nombre: 'correo', etiqueta: 'Correo electrónico', tipo: 'email', ayuda: 'Ejemplo: nombre@dominio.com', autocompletar: 'email', max: 120 },
    { nombre: 'telefono', etiqueta: 'Teléfono', tipo: 'tel', ayuda: 'De 7 a 10 dígitos, sin espacios.', autocompletar: 'tel', max: 10 },
    { nombre: 'direccion', etiqueta: 'Dirección', tipo: 'text', ayuda: 'De 5 a 200 caracteres.', autocompletar: 'street-address', max: 200 },
  ];

  protected readonly guardando = signal(false);
  protected readonly errorGeneral = signal<string | null>(null);
  protected readonly mensajeError = mensajeError;

  protected invalido(campo: Campo): boolean {
    const control = this.formulario.controls[campo];
    return control.invalid && (control.touched || control.dirty);
  }

  protected valido(campo: Campo): boolean {
    const control = this.formulario.controls[campo];
    return control.valid && control.dirty;
  }

  guardar(): void {
    if (this.formulario.invalid || this.guardando()) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.guardando.set(true);
    this.errorGeneral.set(null);

    this.servicio
      .crear(this.formulario.getRawValue())
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (cliente) => {
          this.notificaciones.exito(`Cliente ${cliente.nombres} ${cliente.apellidos} registrado.`);
          this.formulario.reset();
          this.router.navigate(['/clientes']);
        },
        error: (e: HttpErrorResponse) => this.mostrarErrores(e),
      });
  }

  /** 400 y 409: marca cada campo con el mensaje que devolvió la API. */
  private mostrarErrores(e: HttpErrorResponse): void {
    if (e.status !== 400 && e.status !== 409) {
      // 401 y 403 ya los maneja el interceptor de errores
      if (e.status !== 401 && e.status !== 403) {
        this.errorGeneral.set('No se pudo guardar el cliente. Intenta de nuevo.');
      }
      return;
    }

    const problema = leerProblema(e);
    this.errorGeneral.set(problema.detail ?? problema.title ?? 'Revisa los campos marcados.');
    for (const { nombre } of this.campos) {
      const errores = erroresDeCampo(problema, nombre);
      if (errores.length) {
        const control = this.formulario.controls[nombre];
        control.setErrors({ servidor: errores[0] });
        control.markAsTouched();
      }
    }
    setTimeout(() => this.resumen()?.nativeElement.focus());
  }
}
