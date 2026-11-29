import { Observable } from 'rxjs';
import { DatosFormulario, Solicitud, SolicitudEntrada } from './solicitud';

/** Puerto: las solicitudes de un vuelo. Los errores llegan como FalloSolicitudes. */
export abstract class SolicitudesRepositorio {
  abstract listar(vuelo: string): Observable<Solicitud[]>;
  abstract registrar(vuelo: string, solicitud: SolicitudEntrada): Observable<Solicitud>;
}

export interface Borrador {
  guardadoEn: number;
  datos: DatosFormulario;
}

/** Puerto: lo digitado que aún no se ha enviado. */
export abstract class BorradoresRepositorio {
  abstract leer(vuelo: string): Borrador | null;
  abstract guardar(vuelo: string, borrador: Borrador): void;
  abstract borrar(vuelo: string): void;
  abstract borrarTodo(): void;
}

export type ClaveTurno = 'token' | 'dueno' | 'vuelo';

/** Puerto: datos del turno que sobreviven a una recarga. */
export abstract class TurnoRepositorio {
  abstract leer(clave: ClaveTurno): string | null;
  abstract guardar(clave: ClaveTurno, valor: string): void;
  abstract borrar(clave: ClaveTurno): void;
}

/** Puerto: si el agente está viendo la pantalla. */
export abstract class Pantalla {
  abstract visible(): boolean;
}