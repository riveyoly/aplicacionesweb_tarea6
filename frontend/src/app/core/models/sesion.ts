export type Rol = 'Administrador' | 'Consulta';

export interface Usuario {
  id: number;
  nombre: string;
  correo: string;
  rol: Rol;
}

/** Respuesta de POST /api/auth/login y GET /api/auth/me */
export interface Sesion {
  usuario: Usuario;
  expiraUtc: string | null;
}

export interface Credenciales {
  correo: string;
  contrasena: string;
}

/** Respuesta de POST /api/auth/validar-sesion */
export interface ValidacionSesion {
  valida: boolean;
  usuario: Usuario;
  expiraUtc: string;
  validadaUtc: string;
}
