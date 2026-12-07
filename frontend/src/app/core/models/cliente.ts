export interface Cliente {
  id: number;
  nombres: string;
  apellidos: string;
  cedula: string;
  correo: string;
  telefono: string;
  direccion: string;
  fechaRegistro: string;
}

/** Datos del formulario para crear un cliente */
export type NuevoCliente = Omit<Cliente, 'id' | 'fechaRegistro'>;
