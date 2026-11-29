import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, throwError } from 'rxjs';
import { FalloSolicitudes } from '../domain/fallo';
import { SolicitudesRepositorio } from '../domain/puertos';
import { ErrorApi, Solicitud, SolicitudEntrada } from '../domain/solicitud';

/** Muy por encima del p95 (≤ 400 ms) y alineado con los 10 s de la mensajería de aerolíneas. */
export const TIEMPO_LIMITE_MS = 10_000;

/** Adaptador HTTP. Solo aquí se conocen las rutas y los códigos de estado. */
@Injectable()
export class SolicitudesHttp implements SolicitudesRepositorio {
  private readonly http = inject(HttpClient);

  listar(vuelo: string): Observable<Solicitud[]> {
    return this.http.get<{ elementos: Solicitud[] }>(this.ruta(vuelo), { timeout: TIEMPO_LIMITE_MS }).pipe(
      map((respuesta) => respuesta.elementos),
      catchError((error: unknown) => throwError(() => aFallo(error))),
    );
  }

  registrar(vuelo: string, solicitud: SolicitudEntrada): Observable<Solicitud> {
    return this.http
      .post<Solicitud>(this.ruta(vuelo), solicitud, { timeout: TIEMPO_LIMITE_MS })
      .pipe(catchError((error: unknown) => throwError(() => aFallo(error))));
  }

  // La URL solo lleva el código del vuelo: ningún dato personal.
  private ruta(vuelo: string): string {
    return `/api/v1/vuelos/${encodeURIComponent(vuelo)}/solicitudes-asistencia`;
  }
}

function aFallo(error: unknown): FalloSolicitudes {
  const respuesta = error instanceof HttpErrorResponse ? error : null;
  const cuerpo = respuesta?.error as ErrorApi | null | undefined;
  const estado = respuesta?.status ?? 0;
  const mensaje = cuerpo?.mensaje ?? 'No pudimos completar la operación.';

  if (estado === 400 && cuerpo?.campos?.length) {
    return new FalloSolicitudes('validacion', mensaje, cuerpo.campos);
  }
  if (estado === 401) {
    return new FalloSolicitudes('sinSesion', mensaje);
  }
  if (estado === 403 || estado === 404) {
    return new FalloSolicitudes('noDisponible', mensaje);
  }

  // Sin respuesta o error del servidor: no se sabe si la operación se hizo.
  return new FalloSolicitudes(estado === 0 || estado >= 500 ? 'incierto' : 'rechazada', mensaje);
}