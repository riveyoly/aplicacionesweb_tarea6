import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { throwError } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { Login } from './login';

describe('Login', () => {
  let fixture: ComponentFixture<Login>;
  let auth: jasmine.SpyObj<AuthService>;
  let pantalla: HTMLElement;

  const escribir = (id: string, valor: string) => {
    const input = pantalla.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = valor;
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('blur'));
    fixture.detectChanges();
  };
  const boton = () => pantalla.querySelector<HTMLButtonElement>('button[type=submit]')!;

  beforeEach(async () => {
    auth = jasmine.createSpyObj<AuthService>('AuthService', ['login']);
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    }).compileComponents();
    fixture = TestBed.createComponent(Login);
    pantalla = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('tiene etiquetas asociadas a cada campo', () => {
    expect(pantalla.querySelector('label[for=correo]')).not.toBeNull();
    expect(pantalla.querySelector('label[for=contrasena]')).not.toBeNull();
  });

  it('deshabilita el botón mientras el formulario es inválido', () => {
    expect(boton().disabled).toBeTrue();
    escribir('correo', 'no-es-correo');
    expect(pantalla.querySelector('#correo-error')!.textContent).toContain('correo válido');
    expect(boton().disabled).toBeTrue();

    escribir('correo', 'yolanda.rivera@gestion.local');
    escribir('contrasena', 'algo');
    expect(boton().disabled).toBeFalse();
  });

  it('muestra los intentos restantes cuando el servidor responde 401', () => {
    auth.login.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 401,
            error: {
              title: 'Correo o contraseña incorrectos',
              detail: 'Le quedan 4 intento(s) antes de que la cuenta se bloquee.',
            },
          }),
      ),
    );
    escribir('correo', 'yolanda.rivera@gestion.local');
    escribir('contrasena', 'mala');
    boton().click();
    fixture.detectChanges();

    const alerta = pantalla.querySelector('[role=alert]')!.textContent!;
    expect(alerta).toContain('Correo o contraseña incorrectos');
    expect(alerta).toContain('Le quedan 4 intento(s)');
  });

  it('con 429 bloquea el botón y muestra la cuenta regresiva', () => {
    auth.login.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 429,
            error: { title: 'Cuenta bloqueada temporalmente', segundosEspera: 300 },
          }),
      ),
    );
    escribir('correo', 'yolanda.rivera@gestion.local');
    escribir('contrasena', 'mala');
    boton().click();
    fixture.detectChanges();

    expect(pantalla.querySelector('[role=alert]')!.textContent).toContain('5:00');
    expect(boton().disabled).toBeTrue();
  });
});
