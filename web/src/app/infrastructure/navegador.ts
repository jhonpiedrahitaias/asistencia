import { Injectable } from '@angular/core';
import { Borrador, BorradoresRepositorio, ClaveTurno, Pantalla, TurnoRepositorio } from '../domain/puertos';

// Adaptadores del navegador. sessionStorage solo vive en la pestaña: no persiste en la tableta.
const PREFIJO = 'asistencia.';
const BORRADOR = `${PREFIJO}borrador.`;

@Injectable()
export class BorradoresNavegador implements BorradoresRepositorio {
  leer(vuelo: string): Borrador | null {
    const texto = sessionStorage.getItem(BORRADOR + vuelo);
    return texto ? (JSON.parse(texto) as Borrador) : null;
  }

  guardar(vuelo: string, borrador: Borrador): void {
    sessionStorage.setItem(BORRADOR + vuelo, JSON.stringify(borrador));
  }

  borrar(vuelo: string): void {
    sessionStorage.removeItem(BORRADOR + vuelo);
  }

  borrarTodo(): void {
    Object.keys(sessionStorage)
      .filter((clave) => clave.startsWith(BORRADOR))
      .forEach((clave) => sessionStorage.removeItem(clave));
  }
}

@Injectable()
export class TurnoNavegador implements TurnoRepositorio {
  leer(clave: ClaveTurno): string | null {
    return sessionStorage.getItem(PREFIJO + clave);
  }

  guardar(clave: ClaveTurno, valor: string): void {
    sessionStorage.setItem(PREFIJO + clave, valor);
  }

  borrar(clave: ClaveTurno): void {
    sessionStorage.removeItem(PREFIJO + clave);
  }
}

@Injectable()
export class PantallaNavegador implements Pantalla {
  visible(): boolean {
    return document.visibilityState !== 'hidden';
  }
}