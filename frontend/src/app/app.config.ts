import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  provideZoneChangeDetection,
} from '@angular/core';
import {
  provideHttpClient,
  withInterceptors,
  withXsrfConfiguration,
} from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { routes } from './app.routes';
import { credencialesInterceptor } from './core/interceptors/credenciales.interceptor';
import { erroresInterceptor } from './core/interceptors/errores.interceptor';
import { AuthService } from './core/services/auth.service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(
      withInterceptors([credencialesInterceptor, erroresInterceptor]),
      // Protección XSRF: Angular lee la cookie XSRF-TOKEN y envía su valor en el
      // encabezado X-XSRF-TOKEN en cada POST/PUT/DELETE a la misma API.
      withXsrfConfiguration({ cookieName: 'XSRF-TOKEN', headerName: 'X-XSRF-TOKEN' }),
    ),
    // Antes de mostrar la app: token CSRF + recuperar la sesión si existe.
    provideAppInitializer(() => firstValueFrom(inject(AuthService).inicializar())),
  ],
};
