import { Provider } from '@angular/core';
import { BorradoresRepositorio, Pantalla, SolicitudesRepositorio, TurnoRepositorio } from '../domain/puertos';
import { BorradoresNavegador, PantallaNavegador, TurnoNavegador } from './navegador';
import { SolicitudesHttp } from './solicitudes-http';

/** Composición: qué adaptador cumple cada puerto. Cambiar de adaptador es cambiar una línea. */
export const adaptadores: Provider[] = [
  { provide: SolicitudesRepositorio, useClass: SolicitudesHttp },
  { provide: BorradoresRepositorio, useClass: BorradoresNavegador },
  { provide: TurnoRepositorio, useClass: TurnoNavegador },
  { provide: Pantalla, useClass: PantallaNavegador },
];