import { Service } from '@angular/core';
import { DatosFormulario, formularioVacio } from './modelo';

const PREFIJO = 'asistencia.borrador.';
export const CLAVE_VUELO = 'asistencia.vuelo';
export const VIGENCIA_BORRADOR_MS = 30 * 60 * 1000;

/**
 * Conserva lo digitado si se recarga la pestaña o se cae la red, sin guardarlo de forma persistente:
 * sessionStorage solo vive en la pestaña y se borra al guardar, al descartar, al cerrar el turno
 * y tras 30 minutos sin cambios (tabletas compartidas).
 */
@Service()
export class Borradores {
  leer(vuelo: string): DatosFormulario | null {
    const texto = sessionStorage.getItem(PREFIJO + vuelo);
    if (!texto) {
      return null;
    }

    const { guardadoEn, datos } = JSON.parse(texto) as { guardadoEn: number; datos: DatosFormulario };
    if (Date.now() - guardadoEn > VIGENCIA_BORRADOR_MS) {
      this.borrar(vuelo);
      return null;
    }

    return datos;
  }

  guardar(vuelo: string, datos: DatosFormulario): void {
    if (JSON.stringify(datos) === JSON.stringify(formularioVacio())) {
      this.borrar(vuelo);
      return;
    }

    sessionStorage.setItem(PREFIJO + vuelo, JSON.stringify({ guardadoEn: Date.now(), datos }));
  }

  borrar(vuelo: string): void {
    sessionStorage.removeItem(PREFIJO + vuelo);
  }

  borrarTodo(): void {
    Object.keys(sessionStorage)
      .filter((clave) => clave.startsWith(PREFIJO) || clave === CLAVE_VUELO)
      .forEach((clave) => sessionStorage.removeItem(clave));
  }
}