import { ErrorCampo, SERVICIOS, SolicitudEntrada, TIPOS_DOCUMENTO } from './solicitud';

// Las mismas reglas y mensajes del servidor. contratos/casos-validacion.json comprueba que coinciden.
export const NOMBRE_MAXIMO = 60;
export const OBSERVACIONES_MAXIMO = 200;

const NOMBRE = /^[\p{L}\p{M} '\-]+$/u;

const DOCUMENTOS: Record<string, { patron: RegExp; regla: string }> = {
  CC: { patron: /^[0-9]{6,10}$/, regla: 'La cédula de ciudadanía tiene de 6 a 10 dígitos, sin puntos.' },
  CE: { patron: /^[0-9]{6,7}$/, regla: 'La cédula de extranjería tiene de 6 a 7 dígitos.' },
  PA: { patron: /^[A-Z0-9]{6,9}$/, regla: 'El pasaporte tiene de 6 a 9 letras mayúsculas o dígitos.' },
};

export function normalizarNombre(valor: string | null | undefined): string {
  return (valor ?? '').trim().replaceAll('’', "'").normalize('NFC');
}

function esNombreValido(nombre: string): boolean {
  return nombre.length >= 1 && nombre.length <= NOMBRE_MAXIMO && NOMBRE.test(nombre) && /\p{L}/u.test(nombre);
}

export function validarSolicitud(solicitud: SolicitudEntrada): ErrorCampo[] {
  const errores: ErrorCampo[] = [];
  const marcar = (campo: string, mensaje: string) => errores.push({ campo, mensaje });
  const pasajero = solicitud.pasajero;

  for (const campo of ['nombres', 'apellidos'] as const) {
    if (!esNombreValido(normalizarNombre(pasajero?.[campo]))) {
      marcar(`pasajero.${campo}`, 'Usa de 1 a 60 letras, espacios, guion o apóstrofo.');
    }
  }

  const tipo = TIPOS_DOCUMENTO.find((t) => t.codigo === pasajero?.tipoDocumento)?.codigo;
  if (!tipo) {
    marcar('pasajero.tipoDocumento', 'Selecciona el tipo de documento: CC, CE o PA.');
  }

  const numero = pasajero?.numeroDocumento ?? '';
  if (!numero) {
    marcar('pasajero.numeroDocumento', 'Escribe el número de documento.');
  } else if (tipo && !DOCUMENTOS[tipo].patron.test(numero)) {
    marcar('pasajero.numeroDocumento', DOCUMENTOS[tipo].regla);
  }

  if (!SERVICIOS.some((s) => s.codigo === solicitud.codigoServicio)) {
    marcar('codigoServicio', 'Selecciona un código de servicio válido.');
  }

  if (solicitud.acompanante === null || solicitud.acompanante === undefined) {
    marcar('acompanante', 'Indica si viaja con acompañante.');
  }

  if ((solicitud.observaciones ?? '').length > OBSERVACIONES_MAXIMO) {
    marcar('observaciones', 'Las observaciones admiten hasta 200 caracteres.');
  }

  return errores;
}