import { FormControl } from '@angular/forms';
import { esCedulaValida, mensajeError, Validadores } from './validadores';

describe('Validadores', () => {
  it('acepta cédulas ecuatorianas válidas', () => {
    for (const cedula of ['1712345675', '0912345675', '0104567896', '1709876542']) {
      expect(esCedulaValida(cedula)).withContext(cedula).toBeTrue();
    }
  });

  it('rechaza cédulas inválidas', () => {
    for (const cedula of ['', '171234567', '1712345670', '2512345678', '1772345675', '17123A5675']) {
      expect(esCedulaValida(cedula)).withContext(cedula).toBeFalse();
    }
  });

  it('deja pasar el campo vacío (eso lo valida required)', () => {
    expect(Validadores.cedula(new FormControl(''))).toBeNull();
  });

  it('marca errores con mensajes claros', () => {
    const telefono = new FormControl('12', Validadores.telefono);
    const nombre = new FormControl('Ana2', Validadores.soloLetras);
    const correo = new FormControl('ana@dominio', Validadores.correo);

    expect(mensajeError(telefono)).toBe('El teléfono debe tener de 7 a 10 dígitos.');
    expect(mensajeError(nombre)).toBe('Solo se admiten letras y espacios.');
    expect(mensajeError(correo)).toContain('correo válido');
  });

  it('muestra el mensaje que devolvió el servidor', () => {
    const control = new FormControl('x');
    control.setErrors({ servidor: 'Ya existe un cliente con esa cédula.' });
    expect(mensajeError(control)).toBe('Ya existe un cliente con esa cédula.');
  });
});
