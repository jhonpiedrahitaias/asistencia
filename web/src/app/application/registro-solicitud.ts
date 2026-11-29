import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FalloSolicitudes } from '../domain/fallo';
import { BorradoresRepositorio, SolicitudesRepositorio } from '../domain/puertos';
import { aEntrada, DatosFormulario, estaVacio, Solicitud } from '../domain/solicitud';
import { Turno } from './turno';

/** Un borrador más viejo que esto se descarta al volver a leerlo (tabletas compartidas). */
export const VIGENCIA_BORRADOR_MS = 30 * 60 * 1000;

/** Caso de uso: registrar una solicitud sin perder lo digitado. */
@Service()
export class RegistroSolicitud {
  private readonly solicitudes = inject(SolicitudesRepositorio);
  private readonly borradores = inject(BorradoresRepositorio);
  private readonly turno = inject(Turno);

  recuperar(vuelo: string): DatosFormulario | null {
    const borrador = this.borradores.leer(vuelo);
    if (!borrador) {
      return null;
    }
    if (Date.now() - borrador.guardadoEn > VIGENCIA_BORRADOR_MS) {
      this.borradores.borrar(vuelo);
      return null;
    }

    return borrador.datos;
  }

  conservar(vuelo: string, datos: DatosFormulario): void {
    if (estaVacio(datos)) {
      this.borradores.borrar(vuelo);
      return;
    }
    this.borradores.guardar(vuelo, { guardadoEn: Date.now(), datos });
  }

  descartar(vuelo: string): void {
    this.borradores.borrar(vuelo);
  }

  /** Borra el borrador solo si el servidor confirma. Si falla, lanza FalloSolicitudes. */
  async registrar(vuelo: string, datos: DatosFormulario): Promise<Solicitud> {
    try {
      const creada = await firstValueFrom(this.solicitudes.registrar(vuelo, aEntrada(datos)));
      this.borradores.borrar(vuelo);

      return creada;
    } catch (error) {
      if (error instanceof FalloSolicitudes && error.tipo === 'sinSesion') {
        this.turno.vencer();
      }
      throw error;
    }
  }
}