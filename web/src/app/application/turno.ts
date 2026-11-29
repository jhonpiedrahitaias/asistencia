import { inject, Service, signal } from '@angular/core';
import { BorradoresRepositorio, TurnoRepositorio } from '../domain/puertos';

/** Huella del token: basta para saber si vuelve la misma persona, sin guardar otra copia de la credencial. */
function huella(token: string): string {
  let valor = 0x811c9dc5; // FNV-1a: solo para comparar
  for (const letra of token) {
    valor = Math.imul(valor ^ letra.codePointAt(0)!, 0x01000193) >>> 0;
  }

  return valor.toString(16);
}

/** El turno del agente en una tableta compartida. */
@Service()
export class Turno {
  private readonly almacen = inject(TurnoRepositorio);
  private readonly borradores = inject(BorradoresRepositorio);

  readonly token = signal(this.almacen.leer('token'));
  /** El vuelo elegido se recuerda para volver a él tras una recarga. */
  readonly vuelo = signal(this.almacen.leer('vuelo') ?? '');
  /** El servidor rechazó el token: se avisa al pedirlo de nuevo. */
  readonly vencida = signal(false);

  iniciar(token: string): void {
    const dueno = huella(token);
    const anterior = this.almacen.leer('dueno');
    if (anterior && anterior !== dueno) {
      this.borrarTrabajo(); // otra persona en la misma tableta: no ve lo digitado
    }
    this.almacen.guardar('dueno', dueno);
    this.almacen.guardar('token', token);
    this.vencida.set(false);
    this.token.set(token);
  }

  consultar(vuelo: string): void {
    this.almacen.guardar('vuelo', vuelo);
    this.vuelo.set(vuelo);
  }

  /** El token dejó de servir: se pide de nuevo sin perder lo digitado. */
  vencer(): void {
    this.quitarToken();
    this.vencida.set(true);
  }

  cerrar(): void {
    this.quitarToken();
    this.vencida.set(false);
    this.almacen.borrar('dueno');
    this.borrarTrabajo();
  }

  private quitarToken(): void {
    this.almacen.borrar('token');
    this.token.set(null);
  }

  private borrarTrabajo(): void {
    this.borradores.borrarTodo();
    this.almacen.borrar('vuelo');
    this.vuelo.set('');
  }
}