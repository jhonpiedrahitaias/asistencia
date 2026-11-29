import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, defer, of, race, repeat, Subject, tap, timer } from 'rxjs';
import { FalloSolicitudes } from '../domain/fallo';
import { Pantalla, SolicitudesRepositorio } from '../domain/puertos';
import { Solicitud } from '../domain/solicitud';
import { Turno } from './turno';

export const CADA_MS = 5_000;
const MAXIMO_MS = 30_000;

/** Caso de uso: mantener al día la lista de un vuelo. Hay una instancia por pantalla. */
@Injectable()
export class SeguimientoVuelo {
  private readonly solicitudes = inject(SolicitudesRepositorio);
  private readonly pantalla = inject(Pantalla);
  private readonly turno = inject(Turno);
  private readonly alDestruir = inject(DestroyRef);
  private readonly pedirAhora = new Subject<void>();
  private forzar = false;
  private fallos = 0;

  readonly elementos = signal<Solicitud[]>([]);
  readonly actualizadaEn = signal<Date | null>(null);
  readonly error = signal<string | null>(null);
  readonly pausada = signal(false);
  readonly anuncio = signal('');

  /**
   * Consulta cada 5 s sin repetir lo que causó el incidente: nunca hay dos consultas a la vez,
   * ante fallos espera cada vez más (con variación), y no consulta si la pantalla no se ve.
   */
  iniciar(vuelo: string): void {
    defer(() => {
      const omitir = !this.forzar && (this.pausada() || !this.pantalla.visible());
      this.forzar = false;
      return omitir ? of(null) : this.solicitudes.listar(vuelo);
    })
      .pipe(
        tap((elementos) => elementos && this.recibir(elementos)),
        catchError((error: unknown) => {
          this.fallar(error);
          return of(null);
        }),
        repeat({ delay: () => race(timer(this.espera()), this.pedirAhora) }),
        takeUntilDestroyed(this.alDestruir),
      )
      .subscribe();
  }

  actualizar(): void {
    this.forzar = true;
    this.pedirAhora.next();
  }

  alternarPausa(): void {
    this.pausada.update((pausada) => !pausada);
  }

  private espera(): number {
    const base = Math.min(CADA_MS * 2 ** this.fallos, MAXIMO_MS);
    return base * (0.9 + Math.random() * 0.2);
  }

  private recibir(elementos: Solicitud[]): void {
    if (!this.actualizadaEn() || elementos.length !== this.elementos().length) {
      this.anuncio.set(`${elementos.length} solicitudes en el vuelo.`); // solo se anuncian cambios
    }
    this.elementos.set(elementos);
    this.actualizadaEn.set(new Date());
    this.error.set(null);
    this.fallos = 0;
  }

  // Un fallo no vacía la lista: se mantiene lo último que se vio.
  private fallar(error: unknown): void {
    this.fallos++;
    const fallo = error instanceof FalloSolicitudes ? error : null;
    if (fallo?.tipo === 'sinSesion') {
      this.turno.vencer();
    } else if (fallo?.tipo === 'noDisponible') {
      this.elementos.set([]);
      this.error.set(fallo.message);
    } else {
      this.error.set('Sin conexión con el servidor. Se muestran los datos de la última consulta.');
    }
  }
}