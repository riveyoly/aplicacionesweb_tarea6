/**
 * Rutas de la API. Son relativas: Angular y la API se publican en el mismo
 * origen gracias al proxy de "ng serve" (proxy.conf.json). Así las
 * cookies SameSite=Strict viajan y Angular puede leer la cookie XSRF-TOKEN.
 */
export const API = {
  csrf: '/api/auth/csrf',
  login: '/api/auth/login',
  logout: '/api/auth/logout',
  me: '/api/auth/me',
  validarSesion: '/api/auth/validar-sesion',
  clientes: '/api/clientes',
} as const;
