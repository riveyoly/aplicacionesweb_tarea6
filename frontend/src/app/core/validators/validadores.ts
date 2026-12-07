import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const LETRAS = /^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ ]+$/;
const TELEFONO = /^[0-9]{7,10}$/;
const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Misma regla que CedulaEcuatoriana.cs en la API. */
export function esCedulaValida(cedula: string): boolean {
  if (!/^[0-9]{10}$/.test(cedula)) return false;
  const provincia = Number(cedula.substring(0, 2));
  if ((provincia < 1 || provincia > 24) && provincia !== 30) return false;
  if (Number(cedula[2]) >= 6) return false;

  const coeficientes = [2, 1, 2, 1, 2, 1, 2, 1, 2];
  const suma = coeficientes.reduce((total, coef, i) => {
    const producto = Number(cedula[i]) * coef;
    return total + (producto > 9 ? producto - 9 : producto);
  }, 0);
  return (10 - (suma % 10)) % 10 === Number(cedula[9]);
}

/** Los validadores devuelven null si el campo está vacío: de eso se encarga "required". */
const conValor =
  (prueba: (valor: string) => boolean, clave: string): ValidatorFn =>
  (control: AbstractControl): ValidationErrors | null => {
    const valor = String(control.value ?? '').trim();
    return !valor || prueba(valor) ? null : { [clave]: true };
  };

export const Validadores = {
  cedula: conValor(esCedulaValida, 'cedula'),
  soloLetras: conValor((v) => LETRAS.test(v), 'soloLetras'),
  telefono: conValor((v) => TELEFONO.test(v), 'telefono'),
  correo: conValor((v) => CORREO.test(v), 'correo'),
};

/** Texto del primer error de un control, para mostrarlo bajo el campo. */
export function mensajeError(control: AbstractControl | null): string | null {
  if (!control || !control.errors) return null;
  const e = control.errors;
  if (e['required']) return 'Este campo es obligatorio.';
  if (e['minlength']) return `Debe tener al menos ${e['minlength'].requiredLength} caracteres.`;
  if (e['maxlength']) return `Admite máximo ${e['maxlength'].requiredLength} caracteres.`;
  if (e['email'] || e['correo']) return 'Ingresa un correo válido, por ejemplo nombre@dominio.com.';
  if (e['soloLetras']) return 'Solo se admiten letras y espacios.';
  if (e['telefono']) return 'El teléfono debe tener de 7 a 10 dígitos.';
  if (e['cedula']) return 'La cédula no es válida (10 dígitos con dígito verificador).';
  if (e['servidor']) return String(e['servidor']);
  return 'El valor no es válido.';
}
