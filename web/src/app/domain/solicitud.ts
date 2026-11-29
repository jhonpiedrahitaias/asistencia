export const SERVICIOS = [
  { codigo: 'WCHR', nombre: 'No puede caminar distancias largas' },
  { codigo: 'WCHS', nombre: 'No puede usar escaleras' },
  { codigo: 'WCHC', nombre: 'Inmovilidad total' },
  { codigo: 'BLND', nombre: 'Persona ciega o con baja visión' },
  { codigo: 'DEAF', nombre: 'Persona sorda o con baja audición' },
  { codigo: 'DPNA', nombre: 'Discapacidad intelectual o del desarrollo' },
] as const;

export const TIPOS_DOCUMENTO = [
  { codigo: 'CC', nombre: 'Cédula de ciudadanía' },
  { codigo: 'CE', nombre: 'Cédula de extranjería' },
  { codigo: 'PA', nombre: 'Pasaporte' },
] as const;

/** Lo que se envía a la API (forma del contrato). */
export interface SolicitudEntrada {
  pasajero?: {
    nombres?: string | null;
    apellidos?: string | null;
    tipoDocumento?: string | null;
    numeroDocumento?: string | null;
  } | null;
  codigoServicio?: string | null;
  acompanante?: boolean | null;
  observaciones?: string | null;
}

export interface Solicitud {
  id: string;
  codigoVuelo: string;
  estado: 'CONFIRMADA' | 'MEJOR_ESFUERZO';
  registradaEn: string;
  pasajero: { nombreCompleto: string; documentoEnmascarado: string };
  codigoServicio: string;
  acompanante: boolean;
  observaciones: string;
}

export interface ErrorCampo {
  campo: string;
  mensaje: string;
}

export interface ErrorApi {
  codigo: string;
  mensaje: string;
  campos: ErrorCampo[];
}

/** Lo que se digita: todo texto, para enlazarlo a los controles. */
export interface DatosFormulario {
  pasajero: { nombres: string; apellidos: string; tipoDocumento: string; numeroDocumento: string };
  codigoServicio: string;
  acompanante: string; // '', 'si' o 'no': obliga a elegir
  observaciones: string;
}

export function formularioVacio(): DatosFormulario {
  return {
    pasajero: { nombres: '', apellidos: '', tipoDocumento: '', numeroDocumento: '' },
    codigoServicio: '',
    acompanante: '',
    observaciones: '',
  };
}

export function aEntrada(datos: DatosFormulario): SolicitudEntrada {
  return {
    pasajero: { ...datos.pasajero },
    codigoServicio: datos.codigoServicio,
    acompanante: datos.acompanante === '' ? null : datos.acompanante === 'si',
    observaciones: datos.observaciones,
  };
}

export function estaVacio(datos: DatosFormulario): boolean {
  return JSON.stringify(datos) === JSON.stringify(formularioVacio());
}