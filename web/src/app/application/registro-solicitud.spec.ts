import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { FalloSolicitudes } from '../domain/fallo';
import { Borrador, BorradoresRepositorio, SolicitudesRepositorio, TurnoRepositorio } from '../domain/puertos';
import { formularioVacio, Solicitud } from '../domain/solicitud';
import { RegistroSolicitud, VIGENCIA_BORRADOR_MS } from './registro-solicitud';

/** El caso de uso se prueba con adaptadores en memoria: sin HTTP ni navegador. */
describe('RegistroSolicitud', () => {
  const guardados = new Map<string, Borrador>();
  const digitado = { ...formularioVacio(), codigoServicio: 'WCHR' };
  let respuesta = of({ id: 'SA-1' } as Solicitud);

  beforeEach(() => {
    guardados.clear();
    TestBed.configureTestingModule({
      providers: [
        {
          provide: BorradoresRepositorio,
          useValue: {
            leer: (vuelo: string) => guardados.get(vuelo) ?? null,
            guardar: (vuelo: string, borrador: Borrador) => void guardados.set(vuelo, borrador),
            borrar: (vuelo: string) => void guardados.delete(vuelo),
            borrarTodo: () => guardados.clear(),
          } satisfies BorradoresRepositorio,
        },
        { provide: SolicitudesRepositorio, useValue: { listar: () => of([]), registrar: () => respuesta } },
        { provide: TurnoRepositorio, useValue: { leer: () => null, guardar: () => {}, borrar: () => {} } },
      ],
    });
  });

  const crear = () => TestBed.inject(RegistroSolicitud);

  it('borra el borrador cuando el servidor confirma', async () => {
    respuesta = of({ id: 'SA-1' } as Solicitud);
    crear().conservar('AN8120', digitado);

    await crear().registrar('AN8120', digitado);

    expect(guardados.has('AN8120')).toBe(false);
  });

  it('ante un resultado incierto conserva lo digitado', async () => {
    respuesta = throwError(() => new FalloSolicitudes('incierto', 'Sin respuesta'));
    crear().conservar('AN8120', digitado);

    await expect(crear().registrar('AN8120', digitado)).rejects.toThrow('Sin respuesta');

    expect(guardados.has('AN8120')).toBe(true);
  });

  it('descarta un borrador vencido', () => {
    guardados.set('AN8120', { guardadoEn: Date.now() - VIGENCIA_BORRADOR_MS - 1, datos: digitado });

    expect(crear().recuperar('AN8120')).toBeNull();
    expect(guardados.has('AN8120')).toBe(false);
  });
});