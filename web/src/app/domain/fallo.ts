import { ErrorCampo } from './solicitud';

/** Por qué falló una operación, sin hablar de HTTP: cada adaptador lo traduce. */
export type TipoFallo = 'validacion' | 'sinSesion' | 'noDisponible' | 'rechazada' | 'incierto';

export class FalloSolicitudes extends Error {
  constructor(
    readonly tipo: TipoFallo,
    mensaje: string,
    readonly campos: ErrorCampo[] = [],
  ) {
    super(mensaje);
  }
}