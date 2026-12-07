import { HttpInterceptorFn } from '@angular/common/http';

/**
 * Envía las peticiones a la API con withCredentials: true para que el
 * navegador adjunte las cookies de sesión (YolandaSesion) y antiforgery.
 */
export const credencialesInterceptor: HttpInterceptorFn = (req, next) =>
  next(req.url.startsWith('/api/') ? req.clone({ withCredentials: true }) : req);
